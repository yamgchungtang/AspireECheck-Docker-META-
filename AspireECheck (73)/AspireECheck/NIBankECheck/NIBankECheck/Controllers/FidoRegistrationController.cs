using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using System.Security.Cryptography;
using System.Text;

namespace NIBankECheck.Controllers
{
    [ApiController]
    [Route("api/fido")]
    public class FidoRegistrationController : ControllerBase
    {
        private readonly IFido2 _fido2;
        private readonly Identity_DbContext _db;
        private readonly IMemoryCache _cache;
        private static readonly Dictionary<string, CredentialCreateOptions> _tempOptions = new();

        public FidoRegistrationController(IFido2 fido2, Identity_DbContext db, IMemoryCache cache)
        {
            _fido2 = fido2;
            _db = db;
            _cache = cache;
        }

        [HttpPost("register/options")]
        public IActionResult GetRegistrationOptions([FromBody] string username, CancellationToken ct = default)
        {
            var user = new Fido2User
            {
                DisplayName = username,
                Name = username,
                Id = Encoding.UTF8.GetBytes(username)
            };

            var authenticatorSelection = new AuthenticatorSelection
            {
                UserVerification = UserVerificationRequirement.Required,
                AuthenticatorAttachment = AuthenticatorAttachment.Platform
            };

            var options = _fido2.RequestNewCredential(new RequestNewCredentialParams
            {
                User = user,
                ExcludeCredentials = new List<PublicKeyCredentialDescriptor>(),
                AuthenticatorSelection = authenticatorSelection,
                AttestationPreference = AttestationConveyancePreference.Direct,
                Extensions = new AuthenticationExtensionsClientInputs()
            });

            _tempOptions[username] = options;

            return Ok(options);
        }

        [HttpPost("register/verify")]
        public async Task<IActionResult> VerifyRegistration(
            [FromBody] AuthenticatorAttestationRawResponse attestationResponse,
            [FromQuery] string username,
            CancellationToken ct = default)
        {
            try
            {
                if (!_tempOptions.TryGetValue(username, out var options))
                    return BadRequest("Challenge 已過期或不存在");

                var success = await _fido2.MakeNewCredentialAsync(
                    new MakeNewCredentialParams
                    {
                        AttestationResponse = attestationResponse,
                        OriginalOptions = options,
                        IsCredentialIdUniqueToUserCallback = async (args, cancellationToken) =>
                            await _db.IsCredentialIdUniqueToUserAsync(args.CredentialId, cancellationToken)
                    });

                await SaveUserCredential(username, success, ct);

                return Ok(new { status = "success", message = "twFIDO 綁定成功" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { status = "error", message = ex.Message });
            }
        }

        [HttpPost("sign-check/options")]
        public IActionResult GetSignCheckOptions([FromBody] CheckRequest check, CancellationToken ct = default)
        {
            var existingCredentials = _db.GetUserCredentials(check.Username);

            if (existingCredentials.Count == 0)
                return BadRequest("找不到可用的憑證，請先進行 twFIDO 註冊。");

            byte[] transactionData = Encoding.UTF8.GetBytes($"{check.Amount}|{check.Payee}|{check.CheckId}");
            byte[] antiTamperChallenge = SHA256.HashData(transactionData);

            var options = _fido2.GetAssertionOptions(
                new GetAssertionOptionsParams
                {
                    AllowedCredentials = existingCredentials,
                    UserVerification = UserVerificationRequirement.Required,
                    Extensions = new AuthenticationExtensionsClientInputs()
                });

            options.Challenge = antiTamperChallenge;

            _cache.Set($"sign_{check.Username}_options", options.ToJson(), TimeSpan.FromMinutes(5));
            _cache.Set($"sign_{check.Username}_request", check, TimeSpan.FromMinutes(5));

            return Ok(options);
        }

        [HttpPost("sign-check/verify")]
        public async Task<IActionResult> VerifyCheckSignature(
            [FromBody] AuthenticatorAssertionRawResponse clientResponse,
            [FromQuery] string username,
            CancellationToken ct = default)
        {
            try
            {
                var optionsJson = _cache.Get<string>($"sign_{username}_options");
                if (string.IsNullOrWhiteSpace(optionsJson))
                    return BadRequest("AssertionOptions 已過期或不存在");

                var credential = _db.GetCredentialById(clientResponse.Id);
                if (credential is null)
                    return BadRequest("找不到對應的憑證");

                var res = await _fido2.MakeAssertionAsync(
                    new MakeAssertionParams
                    {
                        AssertionResponse = clientResponse,
                        OriginalOptions = AssertionOptions.FromJson(optionsJson),
                        StoredPublicKey = credential.PublicKey,
                        StoredSignatureCounter = credential.SignatureCounter,
                        IsUserHandleOwnerOfCredentialIdCallback = (args, innerCt) => Task.FromResult(true)
                    });

                _db.UpdateSignatureCounter(credential.Id, res.SignCount);

                var checkRequest = _cache.Get<CheckRequest>($"sign_{username}_request");
                if (checkRequest is null)
                    return BadRequest("支票資料已過期或不存在");

                IssueDigitalCheck(checkRequest, clientResponse.Response.AuthenticatorData);

                return Ok(new { status = "success", message = "電子支票簽署成功！" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { status = "error", message = $"簽署失敗: {ex.Message}" });
            }
        }

        [HttpPost("sign-data/options")]
        public IActionResult GetOptionsForSpecificData([FromBody] string base64Data, [FromQuery] string username, CancellationToken ct = default)
        {
            var existingCredentials = _db.GetUserCredentials(username);

            if (existingCredentials.Count == 0)
                return BadRequest("找不到可用的憑證，請先進行 twFIDO 註冊。");

            byte[] rawData = Convert.FromBase64String(base64Data);
            byte[] dataToSign = SHA256.HashData(rawData);

            var options = _fido2.GetAssertionOptions(
                new GetAssertionOptionsParams
                {
                    AllowedCredentials = existingCredentials,
                    UserVerification = UserVerificationRequirement.Required
                });

            options.Challenge = dataToSign;

            _cache.Set($"sign_challenge_{username}_options", options.ToJson(), TimeSpan.FromMinutes(5));

            return Ok(options);
        }

        [HttpPost("sign-data/verify")]
        public async Task<IActionResult> VerifySignDataSignature(
            [FromBody] AuthenticatorAssertionRawResponse clientResponse,
            [FromQuery] string username,
            CancellationToken ct = default)
        {
            try
            {
                var optionsJson = _cache.Get<string>($"sign_challenge_{username}_options");
                if (string.IsNullOrWhiteSpace(optionsJson))
                    return BadRequest("AssertionOptions 已過期或不存在");

                var credential = _db.GetCredentialById(clientResponse.Id);
                if (credential is null)
                    return BadRequest("找不到對應的憑證");

                var res = await _fido2.MakeAssertionAsync(
                    new MakeAssertionParams
                    {
                        AssertionResponse = clientResponse,
                        OriginalOptions = AssertionOptions.FromJson(optionsJson),
                        StoredPublicKey = credential.PublicKey,
                        StoredSignatureCounter = credential.SignatureCounter,
                        IsUserHandleOwnerOfCredentialIdCallback = (args, innerCt) => Task.FromResult(true)
                    });

                _db.UpdateSignatureCounter(credential.Id, res.SignCount);

                byte[] signature = clientResponse.Response.Signature;
                byte[] authData = clientResponse.Response.AuthenticatorData;
                byte[] clientDataJson = clientResponse.Response.ClientDataJson;

                var auditLog = new FidoAuditLog
                {
                    User = username,
                    Sig = Convert.ToBase64String(signature),
                    Data = Convert.ToBase64String(authData),
                    Client = Convert.ToBase64String(clientDataJson),
                    Timestamp = DateTime.UtcNow
                };

                _db.SaveAuditLog(auditLog);

                return Ok(new { status = "success", signedData = auditLog });
            }
            catch (Exception ex)
            {
                return BadRequest(new { status = "error", message = $"簽章驗證失敗: {ex.Message}" });
            }
        }

        public record SignatureAuditRecord(
            string Username,
            string SignatureBase64,
            string AuthenticatorDataBase64,
            string ClientDataJsonBase64,
            uint Counter
        );

        private void FinalizeCheckIssuance(SignatureAuditRecord record)
        {
            var auditLog = new FidoAuditLog
            {
                User = record.Username,
                Sig = record.SignatureBase64,
                Data = record.AuthenticatorDataBase64,
                Client = record.ClientDataJsonBase64,
                Timestamp = DateTime.UtcNow
            };

            _db.SaveAuditLog(auditLog);
        }

        private async Task SaveUserCredential(string username, RegisteredPublicKeyCredential credential, CancellationToken ct = default)
        {
            var entity = new FidoStoredCredential
            {
                Username = username,
                UserHandle = Encoding.UTF8.GetBytes(username),
                CredentialId = credential.Id,
                PublicKey = credential.PublicKey,
                SignatureCounter = credential.SignCount,
                CredType = credential.Type.ToString(),
                IsBackupEligible = credential.IsBackupEligible,
                IsBackedUp = credential.IsBackedUp
            };

            _db.FidoStoredCredentials.Add(entity);
            await _db.SaveChangesAsync(ct);
        }

        private void IssueDigitalCheck(CheckRequest check, byte[] authenticatorData)
        {
            var auditLog = new FidoAuditLog
            {
                User = check.Username,
                Sig = string.Empty,
                Data = Convert.ToBase64String(authenticatorData),
                Client = $"CHECK:{check.CheckId}|PAYEE:{check.Payee}|AMOUNT:{check.Amount}",
                Timestamp = DateTime.UtcNow
            };

            _db.SaveAuditLog(auditLog);
        }
    }
}