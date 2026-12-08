using AutoMapper;
using Azure.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Newtonsoft.Json;
using NIBankECheck.Common;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.shared;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.InputModels;
using NIGateV3._1.OutputModels;
using System.ComponentModel.Design;
using System.Net.Http;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
// Removed: unused, and ambiguous with twPDF's vendored Org.BouncyCastle.Math.EC.ECCurve once the twPDF
// ProjectReference was added (CS0433 - same type/namespace exists in both BouncyCastle.Cryptography and
// twPDFV20241029). NIECheck hit and fixed the identical dead import the same way in AdministrationExController.cs.
//using static Org.BouncyCastle.Math.EC.ECCurve;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 提供用於管理電子支票平台上的身份驗證和使用者管理任務的 API 端點
    /// 包括登入、令牌刷新和密碼管理操作。.
    /// </summary>
    /// <remarks>All actions in this controller require interaction with both the bank and clearing house
    /// platforms, and typically involve token-based authentication. Endpoints are intended for use by authorized
    /// clients managing user access and credentials within the electronic check system. Responses are returned in JSON
    /// format. This controller is decorated with standard ASP.NET Core attributes for routing and API
    /// behavior.</remarks>
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    public class AdministrationController : NIController
    {
        private readonly ISignedDataHelper _helper;
        private readonly SignedDataService _signedDataService;
        private readonly SignedDataServiceWithDb _signedDataServiceWithDb;
        private readonly IMapper _mapper;
        private readonly IHttpContextAccessor _accessor;
        private readonly INIDictionaryService _dictionaryService;
        private readonly IYTBConfig _config;
        private readonly IServiceProvider _serviceProvider;
        //private readonly IDbContextFactory<Identity_DbContext> _contextFactoryIn;
        //private readonly IDbContextFactory<Identity_DbContextOut> _contextFactoryOut;

        private readonly Identity_DbContext _context;
        private readonly Identity_DbContextOut _contextOut;
        private readonly TokenRefreshService _tokenRefreshService;
        private readonly ILogger<AdministrationController> _logger;

        public AdministrationController(
            ISignedDataHelper helper,
            SignedDataService signedDataService,
            SignedDataServiceWithDb signedDataServiceWithDb,
            IHttpContextAccessor accessor,
            INIDictionaryService dictionaryService,
            IYTBConfig config,
            IServiceProvider serviceProvider,
            //IDbContextFactory<Identity_DbContext> contextFactoryIn,
            //IDbContextFactory<Identity_DbContextOut> contextFactoryOut,
            Identity_DbContext context,
            Identity_DbContextOut contextOut,
            IMapper mapper,
            TokenRefreshService tokenRefreshService,
            ILogger<AdministrationController> logger)
        {
            _helper = helper;
            _signedDataService = signedDataService;
            _signedDataServiceWithDb = signedDataServiceWithDb;
            _accessor = accessor;
            _dictionaryService = dictionaryService;
            _config = config;
            _mapper = mapper;
            _serviceProvider = serviceProvider;
            //_contextFactoryIn = contextFactoryIn;
            //_contextFactoryOut = contextFactoryOut;
            _context = context;
            _contextOut = contextOut;
            _tokenRefreshService = tokenRefreshService;
            _logger = logger;
        }

        /// <summary>
        /// 登入票交所電子支票平台及取得令牌, 令牌存於銀行電子支票平台當中
        /// </summary>
        /// <param name="model"></param>
        /// <remarks>銀行平台和票交所平台的交易都需要付有令牌</remarks>
        /// <returns></returns>
        [HttpPost]
        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDt model, CancellationToken ct = default)
        {
            string baseUrl = _config["NIECheckIP"];
            string fullUrl = $"{baseUrl}/api/Login/LoginEx";

            try
            {
                var result = await _signedDataService.PostToUrlAsync<InputLoginDt, RefreshResult_Model>(fullUrl, model, ct: ct);

                if (result?.errorCode == "0")
                {
                    await UpdateTokenCacheAsync(result);
                }

                return result ?? new RefreshResult_Model { errorCode = "1", message = "No response from server" };
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in LoginEx");
                return new RefreshResult_Model
                {
                    errorCode = "1",
                    message = "Login failed. Please try again or contact support."
                };
            }
        }

        /// <summary>
        /// 更新令牌快取
        /// </summary>
        /// <param name="result"></param>
        private async Task UpdateTokenCacheAsync(RefreshResult_Model result)
        {
            //await using (var context = await _contextFactoryIn.CreateDbContextAsync())
            {
                var cacheData = new Dictionary<string, string?>
                {
                    { "Token", result.token },
                    { "RefreshToken", result.refreshToken },
                    { "RefreshTokenExpirationString", result.expirationString }
                };

                foreach (var item in cacheData)
                {
                    await _dictionaryService.HSET(/*context, */"NIECheckIP", item.Key, item.Value);
                }
            }
        }

        /// <summary>
        /// 更新令牌
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<RefreshResult_Model> RefreshToken(CancellationToken ct = default)
        {
            try
            {
                return await _tokenRefreshService.RefreshTokenAsync();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RefreshToken");
                return new RefreshResult_Model
                {
                    errorCode = "1",
                    message = "Token refresh failed. Please try again or contact support."
                };
            }
        }

        /// <summary>
        /// 變更密碼
        /// </summary>
        /// <param name="userData"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize(Roles = "uu")]
        public async Task<Result_Model> EditUserPass([FromBody] InputUserDt userData, CancellationToken ct = default)
        {
            string baseUrl = _config["NIECheckIP"];
            string fullUrl = $"{baseUrl}/api/Account/EditUserPass";

            // ✅ 使用 Factory 建立 context
            //await using (var context = await _contextFactoryIn.CreateDbContextAsync())
            {
                try
                {
                    var tokenModel = new TokenModel
                    {
                        AccessToken = await _dictionaryService.HGET(/*context,*/ "NIECheckIP", "Token") ?? string.Empty,
                        RefreshToken = await _dictionaryService.HGET(/*context,*/ "NIECheckIP", "RefreshToken") ?? string.Empty
                    };

                    Result_Model result;
                    try
                    {
                        result = await _signedDataService.PostToUrlAsync<InputUserDt, Result_Model>(fullUrl, userData, tokenModel.AccessToken, ct);
                    }
                    catch (System.Net.Http.HttpRequestException httpEx) when (httpEx.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        // BUGFIX: the cached NIECheckIP token can go stale between logins. SignedDataHelper's
                        // own SendPayloadXXSave1[Ex]Async paths already retry once with a freshly refreshed
                        // token on a 401 (via RefreshNIECheckTokenAsync/TokenRefreshService), but this call
                        // used SignedDataService.PostToUrlAsync, which has no such retry support - so a stale
                        // token here used to fail outright instead of self-healing like the main send paths.
                        var refreshed = await _tokenRefreshService.RefreshTokenAsync();
                        if (refreshed?.errorCode == "0" && !string.IsNullOrEmpty(refreshed.token))
                            result = await _signedDataService.PostToUrlAsync<InputUserDt, Result_Model>(fullUrl, userData, refreshed.token, ct);
                        else
                            throw;
                    }
                    if (result?.errorCode == "0")
                    {
                        //await UpdateTokenCacheAsync(result);
                    }
                    return result ?? new Result_Model { errorCode = "1", message = "No response from server" };
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in EditUserPass for uid {Uid}", userData?.uid);
                    return new Result_Model
                    {
                        errorCode = "1",
                        message = "Unable to update the password. Please try again or contact support."
                    };
                }
            }
        }

        /// <summary>
        /// Get Computer Name  bios : FQDN
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public string GetComputerName(CancellationToken ct = default)
        {
            string str1 = System.Environment.MachineName;  // returns the computer's NetBIOS name

            string str2 = System.Net.Dns.GetHostName();

            return str1 + " : " + str2;
        }

        /// <summary>
        /// 對指定的輸入字串進行加密，並將結果以結果模型的形式傳回。
        /// </summary>
        /// <param name="strIn">The plain text string to be encrypted. Cannot be null.</param>
        /// <returns>A result model containing the encrypted string in the message property and an error code.</returns>
        [HttpGet]
        [Authorize(Roles = "uu")]
        public Result_Model ProtectString(string strIn, CancellationToken ct = default)
        {
            try
            {
                Result_Model result = new();
                result.errorCode = "0";
                result.message = UseEBag.Encrypt(strIn, "REDACTED_CONFIGURE_LOCALLY");
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProtectString");
                return new Result_Model { errorCode = "1", message = "Unable to encrypt the provided string." };
            }
        }

        /// <summary>
        /// 解密指定的加密字串，並將結果以結果模型的形式傳回。
        /// </summary>
        /// <param name="strIn">The encrypted string to be decrypted. Cannot be null.</param>
        /// <returns>A Result_Model object containing the decrypted string in the message property and an error code indicating
        /// the operation status.</returns>
        [HttpGet]
        [Authorize(Roles = "uu")]
        public Result_Model UnprotectString(string strIn, CancellationToken ct = default)
        {
            try
            {
                Result_Model result = new();
                result.errorCode = "0";
                result.message = UseEBag.Decrypt(strIn, "REDACTED_CONFIGURE_LOCALLY");
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UnprotectString");
                return new Result_Model { errorCode = "1", message = "Unable to decrypt the provided string." };
            }
        }
    }
}