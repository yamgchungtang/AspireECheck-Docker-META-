using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NLog;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

#pragma warning disable CS1591 // missing XML doc comment

namespace NIAdminV1.Controllers;

/// <summary>
/// FIDO2/passkey enrollment, and the step-up signing-intent flow that binds a Face ID/Touch ID
/// approval to a specific document before the custodial signing endpoint will act on it. See
/// Identity/Models/WebAuthnCredential.cs and SigningIntent.cs for the persisted shapes, and
/// Program.cs's AddFido2(...) call for server-domain/origin configuration.
///
/// NOTE ON UNVERIFIED LIBRARY MEMBERS: this controller was written without compiler access to
/// Fido2.AspNet 4.3.2 (this environment can build/run nothing locally - every change here is
/// structural review only, same as the rest of this session's work). Member names corrected so
/// far from real build errors: VerifyAssertionResult has SignCount, not Counter;
/// MakeAssertionParams has no StoredAaGuid at all (removed); AuthenticatorAssertionRawResponse.Id
/// is the base64url STRING form (PublicKeyCredential.id in the spec) - RawId is the byte[] form
/// used for comparison against stored CredentialId columns. RegisteredPublicKeyCredential's
/// Type/AaGuid were never confirmed to exist, so they're deliberately not read (CredType is
/// hardcoded to the one value WebAuthn currently defines; this entity's AaGuid column is left as
/// Guid.Empty and unused). CredentialCreateOptions.User.Id is still an unconfirmed guess - if the
/// build complains about it, that's the next thing to check.
/// </summary>
[Route("/api/[controller]/[action]")]
[Produces("application/json")]
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class PasskeyController : NIAdminV1.Common.NIController
{
    private readonly Logger _logger = LogManager.GetCurrentClassLogger();
    private readonly IFido2 _fido2;
    private readonly UserManager<Custom_IdentityUser> _userManager;
    private readonly Identity_DbContext _context;
    private readonly IDataProtector _ceremonyProtector;
    private readonly IDataProtector _loginCeremonyProtector;
    private readonly IDataProtector _passwordlessLoginCeremonyProtector;
    private readonly IConfiguration _configuration;

    public PasskeyController(
        IFido2 fido2,
        UserManager<Custom_IdentityUser> userManager,
        Identity_DbContext context,
        IDataProtectionProvider dataProtectionProvider,
        IConfiguration configuration)
    {
        _fido2 = fido2;
        _userManager = userManager;
        _context = context;
        _configuration = configuration;
        // Purpose string scopes this protector so it can never decrypt tokens meant for a
        // different feature, even if something else in the app also uses Data Protection.
        _ceremonyProtector = dataProtectionProvider.CreateProtector("NIAdminV1.PasskeyController.RegistrationCeremony");
        // Separate purpose from _ceremonyProtector above - a login ceremony token must never be
        // usable to complete a registration ceremony, or vice versa, even though both are built
        // the same way (IDataProtector.Protect over a small JSON state blob).
        _loginCeremonyProtector = dataProtectionProvider.CreateProtector("NIAdminV1.PasskeyController.LoginCeremony");
        // And a third, separate purpose again for the fully-passwordless flow below - its
        // ceremonyToken has a different shape (just the raw AssertionOptions JSON, no username -
        // see PasswordlessLoginOptions/PasswordlessLoginComplete), so it must never be
        // Unprotect-able by LoginComplete's parsing (which expects LoginCeremonyState's JSON
        // shape) or vice versa. Cross-purpose IDataProtector calls fail fast with a
        // CryptographicException rather than silently decrypting into the wrong shape.
        _passwordlessLoginCeremonyProtector = dataProtectionProvider.CreateProtector("NIAdminV1.PasskeyController.PasswordlessLoginCeremony");
    }

    private async Task<Custom_IdentityUser?> GetCurrentUserAsync()
    {
        string? currentUserName = User?.Identity?.Name;
        if (string.IsNullOrEmpty(currentUserName))
        {
            return null;
        }
        return await _userManager.FindByNameAsync(currentUserName);
    }

    /// <summary>Whether the current user has at least one registered passkey. Client UI uses
    /// this to decide whether to offer step-up signing or fall back to today's flow.</summary>
    [HttpGet]
    public async Task<IActionResult> HasPasskey(CancellationToken ct = default)
    {
        Custom_IdentityUser? currentUser = await GetCurrentUserAsync();
        if (currentUser == null)
        {
            return BadRequest("找不到目前登入的使用者。");
        }

        bool hasPasskey = await _context.WebAuthnCredentials.AnyAsync(c => c.UserId == currentUser.Id, ct);
        return Ok(new { hasPasskey });
    }

    /// <summary>Lists the current user's registered passkeys (id, device name, created date) so
    /// the client can show a per-credential "取消"(cancel/remove) control instead of only the
    /// single yes/no flag HasPasskey returns.</summary>
    [HttpGet]
    public async Task<IActionResult> ListPasskeys(CancellationToken ct = default)
    {
        Custom_IdentityUser? currentUser = await GetCurrentUserAsync();
        if (currentUser == null)
        {
            return BadRequest("找不到目前登入的使用者。");
        }

        var passkeys = await _context.WebAuthnCredentials
            .Where(c => c.UserId == currentUser.Id)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new { id = c.Id, deviceName = c.DeviceName, createdAt = c.CreatedAt })
            .ToListAsync(ct);

        return Ok(passkeys);
    }

    /// <summary>Removes one of the current user's registered passkeys (e.g. a lost phone, or a
    /// PC being retired). Ownership is checked server-side - UserId must match the caller - so
    /// a bare credential Id can't be used to delete someone else's passkey. Removing the user's
    /// last remaining passkey is allowed; it simply reverts them to the not-enrolled state
    /// (HasPasskey -> false), which the soft-gate design already used throughout this
    /// controller and AccountController.EnforceStepUpIfEnrolledAsync treats as "no step-up
    /// required".</summary>
    [HttpPost]
    public async Task<IActionResult> RemovePasskey([FromBody] RemovePasskeyInput input, CancellationToken ct = default)
    {
        Custom_IdentityUser? currentUser = await GetCurrentUserAsync();
        if (currentUser == null)
        {
            return BadRequest("找不到目前登入的使用者。");
        }

        WebAuthnCredential? credential = await _context.WebAuthnCredentials
            .FirstOrDefaultAsync(c => c.Id == input.Id && c.UserId == currentUser.Id, ct);
        if (credential == null)
        {
            return BadRequest("找不到這個 Passkey，或它不屬於目前登入的使用者。");
        }

        _context.WebAuthnCredentials.Remove(credential);
        await _context.SaveChangesAsync(ct);

        return Ok(new { success = true });
    }

    /// <summary>Step 1 of passkey registration: builds a WebAuthn credential-creation challenge
    /// for the current user. ExcludeCredentials lists their already-registered credentials so
    /// the same device/key can't register twice. The returned ceremonyToken is encrypted/signed
    /// (ASP.NET Core Data Protection) server-side state, NOT something the client can edit -
    /// RegisterComplete decrypts it to recover the exact challenge this call issued, so a
    /// tampered echo can never substitute a different challenge.</summary>
    [HttpPost]
    public async Task<IActionResult> RegisterOptions(CancellationToken ct = default)
    {
        try
        {
            Custom_IdentityUser? currentUser = await GetCurrentUserAsync();
            if (currentUser == null)
            {
                return BadRequest("找不到目前登入的使用者。");
            }

            List<byte[]> existingCredentialIds = await _context.WebAuthnCredentials
                .Where(c => c.UserId == currentUser.Id)
                .Select(c => c.CredentialId)
                .ToListAsync(ct);
            List<PublicKeyCredentialDescriptor> excludeCredentials = existingCredentialIds
                .Select(id => new PublicKeyCredentialDescriptor(id))
                .ToList();

            Fido2User fido2User = new Fido2User
            {
                Id = Encoding.UTF8.GetBytes(currentUser.Id),
                Name = currentUser.UserName ?? currentUser.Id,
                DisplayName = currentUser.Uname ?? currentUser.UserName ?? currentUser.Id,
            };

            CredentialCreateOptions options = _fido2.RequestNewCredential(new RequestNewCredentialParams
            {
                User = fido2User,
                ExcludeCredentials = excludeCredentials,
                AuthenticatorSelection = new AuthenticatorSelection
                {
                    AuthenticatorAttachment = AuthenticatorAttachment.Platform,
                    UserVerification = UserVerificationRequirement.Required,
                    // Preferred (not Required): a discoverable/resident credential is what makes
                    // the fully-passwordless login flow (PasswordlessLoginOptions/Complete below)
                    // able to find this credential with no username/AllowedCredentials filter at
                    // all - but Required would hard-fail registration on any authenticator that
                    // doesn't support resident keys, breaking the username-first flow's own
                    // registration for no reason, since that flow never needed this. A passkey
                    // registered before this change (Discouraged) is not discoverable - it keeps
                    // working fine with username-first login, but won't surface for passwordless
                    // login until re-registered.
                    ResidentKey = ResidentKeyRequirement.Preferred,
                },
                AttestationPreference = AttestationConveyancePreference.None,
            });

            string ceremonyToken = _ceremonyProtector.Protect(options.ToJson());

            return Ok(new { options, ceremonyToken });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("建立 Passkey 註冊挑戰失敗: " + ex.Message);
        }
    }

    /// <summary>Step 2 of passkey registration: verifies the browser's attestation response
    /// against the ceremonyToken from RegisterOptions and stores the new credential.</summary>
    [HttpPost]
    public async Task<IActionResult> RegisterComplete([FromBody] RegisterPasskeyCompleteInput input, CancellationToken ct = default)
    {
        try
        {
            Custom_IdentityUser? currentUser = await GetCurrentUserAsync();
            if (currentUser == null)
            {
                return BadRequest("找不到目前登入的使用者。");
            }

            string optionsJson;
            try
            {
                optionsJson = _ceremonyProtector.Unprotect(input.CeremonyToken);
            }
            catch (Exception)
            {
                return BadRequest("註冊挑戰已失效或遭竄改，請重新開始註冊。");
            }
            CredentialCreateOptions options = CredentialCreateOptions.FromJson(optionsJson);

            IsCredentialIdUniqueToUserAsyncDelegate isUniqueCallback = async (args, cancellationToken) =>
            {
                bool exists = await _context.WebAuthnCredentials
                    .AnyAsync(c => c.CredentialId == args.CredentialId, cancellationToken);
                return !exists;
            };

            RegisteredPublicKeyCredential result = await _fido2.MakeNewCredentialAsync(
                new MakeNewCredentialParams
                {
                    AttestationResponse = input.AttestationResponse,
                    OriginalOptions = options,
                    IsCredentialIdUniqueToUserCallback = isUniqueCallback,
                },
                cancellationToken: ct);

            WebAuthnCredential credential = new WebAuthnCredential
            {
                Id = Guid.NewGuid(),
                UserId = currentUser.Id,
                CredentialId = result.Id,
                PublicKey = result.PublicKey,
                // The user handle is the Id we set on Fido2User in RegisterOptions, not
                // something MakeNewCredentialAsync's result hands back - see this
                // controller's class-level remarks.
                UserHandle = options.User.Id,
                SignatureCounter = result.SignCount,
                // WebAuthn currently defines exactly one credential type ("public-key"); hardcoded
                // rather than read off the result - see this controller's class-level remarks.
                CredType = "public-key",
                AaGuid = Guid.Empty,
                DeviceName = input.DeviceName,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            _context.WebAuthnCredentials.Add(credential);
            await _context.SaveChangesAsync(ct);

            return Ok(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("Passkey 註冊失敗: " + ex.Message);
        }
    }

    /// <summary>Step 1 of step-up signing: hashes the document/payload the user is about to
    /// sign, creates a SigningIntent row binding that hash to a fresh WebAuthn assertion
    /// challenge, and returns both to the client. VerifySigningIntent (and later the real
    /// custodial signing call) checks against this same intent before anything gets signed.</summary>
    [HttpPost]
    public async Task<IActionResult> BeginSigningIntent([FromBody] BeginSigningIntentInput input, CancellationToken ct = default)
    {
        try
        {
            Custom_IdentityUser? currentUser = await GetCurrentUserAsync();
            if (currentUser == null)
            {
                return BadRequest("找不到目前登入的使用者。");
            }

            List<byte[]> allowedCredentialIds = await _context.WebAuthnCredentials
                .Where(c => c.UserId == currentUser.Id)
                .Select(c => c.CredentialId)
                .ToListAsync(ct);
            if (allowedCredentialIds.Count == 0)
            {
                return BadRequest("尚未註冊 Passkey/Face ID，無法進行簽章前的身分驗證。");
            }

            AssertionOptions options = _fido2.GetAssertionOptions(new GetAssertionOptionsParams
            {
                AllowedCredentials = allowedCredentialIds
                    .Select(id => new PublicKeyCredentialDescriptor(id))
                    .ToList(),
                UserVerification = UserVerificationRequirement.Required,
            });

            byte[] documentHash = SHA256.HashData(Encoding.UTF8.GetBytes(input.PayloadJson ?? ""));

            SigningIntent intent = new SigningIntent
            {
                IntentId = Guid.NewGuid(),
                UserId = currentUser.Id,
                DocumentHash = documentHash,
                Challenge = options.Challenge,
                OptionsJson = options.ToJson(),
                Status = SigningIntentStatus.PendingAuth,
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(2),
            };
            _context.SigningIntents.Add(intent);
            await _context.SaveChangesAsync(ct);

            return Ok(new { intentId = intent.IntentId, options });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("建立簽章驗證挑戰失敗: " + ex.Message);
        }
    }

    /// <summary>Step 2 of step-up signing: verifies the browser's assertion response against
    /// the pending SigningIntent and marks it Verified. The actual custodial signing endpoint
    /// (not implemented here yet) still has to re-check Status == Verified, not expired, AND
    /// that a fresh hash of what's actually being submitted still matches DocumentHash, before
    /// it signs anything - this endpoint only proves "the user approved via Face ID/Touch ID",
    /// it does not itself authorize a signature.</summary>
    [HttpPost]
    public async Task<IActionResult> VerifySigningIntent([FromBody] VerifySigningIntentInput input, CancellationToken ct = default)
    {
        try
        {
            Custom_IdentityUser? currentUser = await GetCurrentUserAsync();
            if (currentUser == null)
            {
                return BadRequest("找不到目前登入的使用者。");
            }

            SigningIntent? intent = await _context.SigningIntents
                .FirstOrDefaultAsync(i => i.IntentId == input.IntentId, ct);
            if (intent == null || intent.UserId != currentUser.Id)
            {
                return BadRequest("找不到對應的簽章驗證請求。");
            }
            if (intent.Status != SigningIntentStatus.PendingAuth)
            {
                return BadRequest("此簽章驗證請求已被使用或已失效，請重新開始。");
            }
            if (intent.ExpiresAt < DateTimeOffset.UtcNow)
            {
                intent.Status = SigningIntentStatus.Expired;
                await _context.SaveChangesAsync(ct);
                return BadRequest("簽章驗證請求已逾期，請重新開始。");
            }

            WebAuthnCredential? credential = await _context.WebAuthnCredentials.FirstOrDefaultAsync(
                c => c.UserId == currentUser.Id && c.CredentialId == input.AssertionResponse.RawId, ct);
            if (credential == null)
            {
                return BadRequest("找不到對應的 Passkey 憑證。");
            }

            AssertionOptions options = AssertionOptions.FromJson(intent.OptionsJson);

            IsUserHandleOwnerOfCredentialIdAsync isOwnerCallback = async (args, cancellationToken) =>
            {
                return await _context.WebAuthnCredentials.AnyAsync(
                    c => c.UserId == currentUser.Id &&
                         c.CredentialId == args.CredentialId &&
                         c.UserHandle == args.UserHandle,
                    cancellationToken);
            };

            VerifyAssertionResult result = await _fido2.MakeAssertionAsync(
                new MakeAssertionParams
                {
                    AssertionResponse = input.AssertionResponse,
                    OriginalOptions = options,
                    StoredPublicKey = credential.PublicKey,
                    StoredSignatureCounter = credential.SignatureCounter,
                    IsUserHandleOwnerOfCredentialIdCallback = isOwnerCallback,
                },
                cancellationToken: ct);

            credential.SignatureCounter = result.SignCount;
            intent.Status = SigningIntentStatus.Verified;
            await _context.SaveChangesAsync(ct);

            return Ok(new { success = true, intentId = intent.IntentId });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("簽章前的身分驗證失敗: " + ex.Message);
        }
    }

    /// <summary>Internal state packed into LoginOptions' ceremonyToken (IDataProtector-protected,
    /// same pattern as RegisterOptions' ceremonyToken) - carries BOTH the exact AssertionOptions
    /// issued AND which user they were issued for, so LoginComplete never has to trust whatever
    /// username the client echoes back to it.</summary>
    private sealed class LoginCeremonyState
    {
        public string UserName { get; set; } = "";
        public string OptionsJson { get; set; } = "";
    }

    /// <summary>Step 1 of username-first passwordless login: given a username, returns a WebAuthn
    /// assertion challenge against that user's registered passkey credential(s). [AllowAnonymous]
    /// - the caller has no JWT yet, this IS how one gets obtained.
    ///
    /// Deliberately returns the same-shaped response whether or not the username exists or has a
    /// passkey registered (an AssertionOptions with an empty AllowedCredentials list is still a
    /// valid-looking challenge) - this endpoint must not let an anonymous caller distinguish
    /// "no such user" from "user has no passkey" from "user has a passkey": LoginComplete below
    /// re-derives everything it needs from the ceremonyToken and re-checks it independently, so
    /// nothing returned here is trusted on its own anyway.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> LoginOptions([FromBody] LoginOptionsInput input, CancellationToken ct = default)
    {
        try
        {
            Custom_IdentityUser? user = string.IsNullOrWhiteSpace(input.UserName)
                ? null
                : await _userManager.FindByNameAsync(input.UserName.Trim());

            List<PublicKeyCredentialDescriptor> allowedCredentials = new();
            if (user != null)
            {
                List<byte[]> credentialIds = await _context.WebAuthnCredentials
                    .Where(c => c.UserId == user.Id)
                    .Select(c => c.CredentialId)
                    .ToListAsync(ct);
                allowedCredentials = credentialIds.Select(id => new PublicKeyCredentialDescriptor(id)).ToList();
            }

            AssertionOptions options = _fido2.GetAssertionOptions(new GetAssertionOptionsParams
            {
                AllowedCredentials = allowedCredentials,
                UserVerification = UserVerificationRequirement.Required,
            });

            string stateJson = JsonSerializer.Serialize(new LoginCeremonyState
            {
                UserName = user?.UserName ?? input.UserName?.Trim() ?? "",
                OptionsJson = options.ToJson(),
            });
            string ceremonyToken = _loginCeremonyProtector.Protect(stateJson);

            return Ok(new { options, ceremonyToken });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("建立登入挑戰失敗: " + ex.Message);
        }
    }

    /// <summary>Step 2: verifies the browser's assertion against the ceremonyToken from
    /// LoginOptions, and on success issues a JWT - the passkey equivalent of what password-based
    /// login (LoginController -&gt; ILoginService.Login/LoginEx) issues today.
    ///
    /// CAVEAT: ILoginService's own token-minting code is not visible from source - it lives in
    /// the precompiled YTBUserInfo.dll this project references by HintPath, not in anything this
    /// session can read or edit (same category of constraint as this controller's own
    /// "UNVERIFIED LIBRARY MEMBERS" class remark above, just a different dependency). The claim
    /// shape IssueJwtForUserAsync below builds was therefore verified by reading NIAdminV1's own
    /// JwtBearer setup (Program.cs's AddAuthentication/AddJwtBearer block) rather than by
    /// decoding a real issued token: that setup sets no custom NameClaimType/RoleClaimType on
    /// TokenValidationParameters, and ASP.NET Core's inbound JWT claim mapping - whichever of its
    /// two variants ends up active - only ever rewrites SHORT registered claim names (e.g. "sub",
    /// "name", "role") into long System.Security.Claims.ClaimTypes URIs, never the other
    /// direction. So a claim that already uses the long ClaimTypes.Name/ClaimTypes.Role URI as
    /// its own Type - which is exactly what IssueJwtForUserAsync writes - passes through
    /// unchanged either way, and User.Identity.Name / User.IsInRole resolve correctly regardless
    /// of which mapping mode is active. ApiTestClientBlazor's own Login.razor was checked too:
    /// the role/claim/branch info it shows after login comes from a separate authenticated
    /// QueryUsers call keyed by username, not from decoding this token - so this token only has
    /// to authenticate correctly, not carry a specific role/claim payload of its own.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> LoginComplete([FromBody] LoginCompleteInput input, CancellationToken ct = default)
    {
        try
        {
            LoginCeremonyState? state;
            try
            {
                string stateJson = _loginCeremonyProtector.Unprotect(input.CeremonyToken);
                state = JsonSerializer.Deserialize<LoginCeremonyState>(stateJson);
            }
            catch (Exception)
            {
                return BadRequest("登入挑戰已失效或遭竄改，請重新開始登入。");
            }
            if (state == null || string.IsNullOrEmpty(state.UserName))
            {
                return BadRequest("找不到使用者，請重新開始登入。");
            }

            Custom_IdentityUser? currentUser = await _userManager.FindByNameAsync(state.UserName);
            if (currentUser == null)
            {
                return BadRequest("找不到使用者，請重新開始登入。");
            }

            WebAuthnCredential? credential = await _context.WebAuthnCredentials.FirstOrDefaultAsync(
                c => c.UserId == currentUser.Id && c.CredentialId == input.AssertionResponse.RawId, ct);
            if (credential == null)
            {
                return BadRequest("找不到對應的 Passkey 憑證。");
            }

            AssertionOptions options = AssertionOptions.FromJson(state.OptionsJson);

            IsUserHandleOwnerOfCredentialIdAsync isOwnerCallback = async (args, cancellationToken) =>
            {
                return await _context.WebAuthnCredentials.AnyAsync(
                    c => c.UserId == currentUser.Id &&
                         c.CredentialId == args.CredentialId &&
                         c.UserHandle == args.UserHandle,
                    cancellationToken);
            };

            VerifyAssertionResult result = await _fido2.MakeAssertionAsync(
                new MakeAssertionParams
                {
                    AssertionResponse = input.AssertionResponse,
                    OriginalOptions = options,
                    StoredPublicKey = credential.PublicKey,
                    StoredSignatureCounter = credential.SignatureCounter,
                    IsUserHandleOwnerOfCredentialIdCallback = isOwnerCallback,
                },
                cancellationToken: ct);

            credential.SignatureCounter = result.SignCount;
            await _context.SaveChangesAsync(ct);

            string token = await IssueJwtForUserAsync(currentUser);
            return Ok(new { token, userName = currentUser.UserName });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("Passkey 登入失敗: " + ex.Message);
        }
    }

    /// <summary>Mints a JWT equivalent to what password-based login issues - see LoginComplete's
    /// own remarks above for why this claim shape (not a decoded real token) is the basis, and
    /// why it's still correct. Signed with the same JWT:Secret/ValidIssuer/ValidAudience
    /// NIAdminV1's own JwtBearer validation uses (Program.cs), for the same
    /// JWT:TokenValidityInMinutes lifetime password logins use (appsettings.json), so this token
    /// is accepted by every endpoint exactly like a password-issued one.</summary>
    private async Task<string> IssueJwtForUserAsync(Custom_IdentityUser user)
    {
        List<Claim> claims = new()
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.UserName ?? ""),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        foreach (string role in await _userManager.GetRolesAsync(user))
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }
        claims.AddRange(await _userManager.GetClaimsAsync(user));

        double validityMinutes = double.TryParse(_configuration["JWT:TokenValidityInMinutes"], out double parsedMinutes)
            ? parsedMinutes
            : 480;
        SymmetricSecurityKey signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["JWT:Secret"] ?? ""));
        SigningCredentials signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        JwtSecurityToken jwtToken = new JwtSecurityToken(
            issuer: _configuration["JWT:ValidIssuer"],
            audience: _configuration["JWT:ValidAudience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(validityMinutes),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(jwtToken);
    }

    /// <summary>Step 1 of fully-passwordless login: no username at all - AllowedCredentials is
    /// left empty, so the returned AssertionOptions puts no restriction on which credential the
    /// browser may use. navigator.credentials.get() with an empty/absent allowCredentials list
    /// triggers the browser/OS's own "pick a passkey for this site" discoverable-credential flow
    /// (webauthn.js's existing webauthnGetAssertion already handles this - it only ever touches
    /// allowCredentials when the server actually sent one). Only passkeys registered with a
    /// resident/discoverable key (RegisterOptions' ResidentKey, now Preferred - see its own
    /// remarks) can be found this way; a non-resident passkey still works fine through
    /// LoginOptions/LoginComplete above, just not through this flow.</summary>
    [HttpPost]
    [AllowAnonymous]
    public IActionResult PasswordlessLoginOptions(CancellationToken ct = default)
    {
        try
        {
            AssertionOptions options = _fido2.GetAssertionOptions(new GetAssertionOptionsParams
            {
                AllowedCredentials = new List<PublicKeyCredentialDescriptor>(),
                UserVerification = UserVerificationRequirement.Required,
            });

            // No username to pin here - that is the whole point of this flow. Only the challenge
            // itself needs protecting against tampering; PasswordlessLoginComplete identifies
            // the user from the assertion's own credential, not from anything this token says.
            string ceremonyToken = _passwordlessLoginCeremonyProtector.Protect(options.ToJson());

            return Ok(new { options, ceremonyToken });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("建立登入挑戰失敗: " + ex.Message);
        }
    }

    /// <summary>Step 2 of fully-passwordless login: unlike LoginComplete above, no username is
    /// known at all going in - the user is identified from the assertion the browser returns,
    /// by matching input.AssertionResponse.RawId against a stored WebAuthnCredential.CredentialId
    /// (instead of LoginComplete's username -&gt; user -&gt; that user's credentials direction).
    /// MakeAssertionAsync's own IsUserHandleOwnerOfCredentialIdCallback then independently
    /// cross-checks that the same credential's stored UserHandle actually belongs to that same
    /// user, exactly as LoginComplete does - this just resolves who the user even is the other
    /// way around.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> PasswordlessLoginComplete([FromBody] PasswordlessLoginCompleteInput input, CancellationToken ct = default)
    {
        try
        {
            string optionsJson;
            try
            {
                optionsJson = _passwordlessLoginCeremonyProtector.Unprotect(input.CeremonyToken);
            }
            catch (Exception)
            {
                return BadRequest("登入挑戰已失效或遭竄改，請重新開始登入。");
            }

            WebAuthnCredential? credential = await _context.WebAuthnCredentials
                .FirstOrDefaultAsync(c => c.CredentialId == input.AssertionResponse.RawId, ct);
            if (credential == null)
            {
                return BadRequest("找不到對應的 Passkey 憑證，請改用帳號登入，或重新註冊 Passkey 後再試。");
            }

            Custom_IdentityUser? currentUser = await _userManager.FindByIdAsync(credential.UserId);
            if (currentUser == null)
            {
                return BadRequest("找不到對應的使用者。");
            }

            AssertionOptions options = AssertionOptions.FromJson(optionsJson);

            IsUserHandleOwnerOfCredentialIdAsync isOwnerCallback = async (args, cancellationToken) =>
            {
                return await _context.WebAuthnCredentials.AnyAsync(
                    c => c.UserId == currentUser.Id &&
                         c.CredentialId == args.CredentialId &&
                         c.UserHandle == args.UserHandle,
                    cancellationToken);
            };

            VerifyAssertionResult result = await _fido2.MakeAssertionAsync(
                new MakeAssertionParams
                {
                    AssertionResponse = input.AssertionResponse,
                    OriginalOptions = options,
                    StoredPublicKey = credential.PublicKey,
                    StoredSignatureCounter = credential.SignatureCounter,
                    IsUserHandleOwnerOfCredentialIdCallback = isOwnerCallback,
                },
                cancellationToken: ct);

            credential.SignatureCounter = result.SignCount;
            await _context.SaveChangesAsync(ct);

            string token = await IssueJwtForUserAsync(currentUser);
            return Ok(new { token, userName = currentUser.UserName });
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
            return BadRequest("Passkey 登入失敗: " + ex.Message);
        }
    }
}
