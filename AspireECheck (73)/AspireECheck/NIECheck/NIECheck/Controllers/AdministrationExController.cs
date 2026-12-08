using AutoMapper;
using Azure.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Newtonsoft.Json;
using NIECheck.Common;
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
    public class AdministrationExController : NIController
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
       

        public AdministrationExController(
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
           
            IMapper mapper)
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
            
        }

        /// <summary>
        /// 登入票交所電子支票平台及取得令牌, 令牌存於銀行電子支票平台當中
        /// </summary>
        /// <param name="model"></param>
        /// <remarks>銀行平台和票交所平台的交易都需要付有令牌</remarks>
        /// <returns></returns>
        [HttpPost]
        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDtEx model, CancellationToken ct = default)
        {
            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == model.Code, ct);
            string baseUrl = bankData.WebIP;
            string fullUrl = $"{baseUrl}/api/Login/LoginEx";

            InputLoginDt inputLoginDt = JsonCloner.DeepClone<InputLoginDtEx, InputLoginDt>(model);
            try
            {
                var result = await _signedDataService.PostToUrlAsync<InputLoginDt, RefreshResult_Model>(fullUrl, inputLoginDt, ct: ct);

                if (result?.errorCode == "0")
                {
                    await UpdateTokenCacheAsync(result, model.Code);
                }

                return result ?? new RefreshResult_Model { errorCode = "1", message = "No response from server" };
            }
            catch (Exception ex)
            {
                return new RefreshResult_Model
                {
                    errorCode = "1",
                    message = ex.Message
                };
            }
        }

        /// <summary>
        /// 更新令牌快取
        /// </summary>
        /// <param name="result"></param>
        private async Task UpdateTokenCacheAsync(RefreshResult_Model result, string code)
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
                    await _dictionaryService.HSET("JWT"+ code, item.Key, item.Value);
                }
            }
        }

        
        /// <summary>
        /// 更新令牌
        /// </summary>
        /// <param name="code">7 digit bank code</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<RefreshResult_Model> RefreshToken(string code, CancellationToken ct = default)
        {
            //string baseUrl = _config["NIECheckIP"];
            //string fullUrl = $"{baseUrl}/api/Login/RefreshToken";

            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == code, ct);
            string baseUrl = bankData.WebIP;
            string fullUrl = $"{baseUrl}/api/Login/RefreshToken";

            {
                var tokenModel = new TokenModel
                {
                    AccessToken = await _dictionaryService.HGET("JWT" + code, "Token") ?? string.Empty,
                    RefreshToken = await _dictionaryService.HGET("JWT" + code, "RefreshToken") ?? string.Empty
                };

                try
                {
                    var refreshTokenExpirationString = await _dictionaryService.HGET("NIECheckIP", "RefreshTokenExpirationString") ?? string.Empty;

                    if (!DateTimeOffset.TryParseExact(
                           refreshTokenExpirationString,
                           "yyyyMMddHHmmssfff",
                           System.Globalization.CultureInfo.InvariantCulture,
                           System.Globalization.DateTimeStyles.AssumeLocal,
                           out var dtExpire))
                    {
                        throw new Exception($"Invalid RefreshTokenExpirationString format: ");
                    }
                    DateTimeOffset dtNow = DateTimeOffset.Now;

                    if (dtExpire > dtNow)
                    {
                        throw new Exception($"Refresh token has not expired");
                    }



                    var result = await _signedDataService.PostToUrlAsync<TokenModel, RefreshResult_Model>(fullUrl, tokenModel, ct: ct);
                    if (result?.errorCode == "0")
                    {
                        await UpdateTokenCacheAsync(result, code);
                    }
                    return result ?? new RefreshResult_Model { errorCode = "1", message = "No response from server" };
                }
                catch (Exception ex)
                {
                    return new RefreshResult_Model
                    {
                        errorCode = "1",
                        message = ex.Message
                    };
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task RefreshAllToken(CancellationToken ct = default)
        {
            var listBank =  await _context.BankInfoDBs.ToListAsync(ct);
            foreach(var bank in listBank)
            {
                var code = bank.Code;
                await RefreshToken(code, ct);
            }
        }
            //public async Task<RefreshResult_Model> RefreshToken0(string code)
            //{
            //    string baseUrl = _config["NIECheckIP"];
            //    string fullUrl = $"{baseUrl}/api/Login/RefreshToken";

            //    // ✅ 使用 Factory 建立 context
            //    //await using (var context = await _contextFactoryIn.CreateDbContextAsync())
            //    {
            //        var tokenModel = new TokenModel
            //        {
            //            AccessToken = await _dictionaryService.HGET(/*context,*/ "NIECheckIP", "Token") ?? string.Empty,
            //            RefreshToken = await _dictionaryService.HGET(/*context,*/ "NIECheckIP", "RefreshToken") ?? string.Empty
            //        };


            //        try
            //        {
            //            var refreshTokenExpirationString = await _dictionaryService.HGET("NIECheckIP", "RefreshTokenExpirationString") ?? string.Empty;

            //            if (!DateTimeOffset.TryParseExact(
            //                   refreshTokenExpirationString,
            //                   "yyyyMMddHHmmssfff",
            //                   System.Globalization.CultureInfo.InvariantCulture,
            //                   System.Globalization.DateTimeStyles.AssumeLocal,
            //                   out var dtExpire))
            //            {
            //                throw new Exception($"Invalid RefreshTokenExpirationString format: ");
            //            }
            //            DateTimeOffset dtNow = DateTimeOffset.Now;

            //            if (dtExpire > dtNow)
            //            {
            //                throw new Exception($"Refresh token has not expired");
            //            }
            //            var result = await _signedDataService.PostToUrlAsync<TokenModel, RefreshResult_Model>(fullUrl, tokenModel);
            //            if (result?.errorCode == "0")
            //            {
            //                await UpdateTokenCacheAsync(result, code);
            //            }
            //            return result ?? new RefreshResult_Model { errorCode = "1", message = "No response from server" };
            //        }
            //        catch (Exception ex)
            //        {
            //            return new RefreshResult_Model
            //            {
            //                errorCode = "1",
            //                message = ex.Message
            //            };
            //        }
            //    }
            //}
            /// <summary>
            /// 變更密碼
            /// </summary>
            /// <param name="userData"></param>
            /// <returns></returns>
        [HttpPost]
        public async Task<Result_Model> EditUserPass([FromBody] InputUserDtEx userData, CancellationToken ct = default)
        {
            //string baseUrl = _config["NIECheckIP"];
            //string fullUrl = $"{baseUrl}/api/Account/EditUserPass";

            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == userData.Code, ct);
            string baseUrl = bankData.WebIP;
            string fullUrl = $"{baseUrl}/api/Login/EditUserPass";

            InputUserDt inputLoginDt = JsonCloner.DeepClone<InputUserDtEx, InputUserDt>(userData);

            // ✅ 使用 Factory 建立 context
            //await using (var context = await _contextFactoryIn.CreateDbContextAsync())
            {
                var tokenModel = new TokenModel
                {
                    AccessToken = await _dictionaryService.HGET("JWT" + userData.Code, "Token") ?? string.Empty,
                    RefreshToken = await _dictionaryService.HGET("JWT" + userData.Code, "RefreshToken") ?? string.Empty
                };

                try
                {
                    var result = await _signedDataService.PostToUrlAsync<InputUserDt, Result_Model>(fullUrl, inputLoginDt, tokenModel.AccessToken, ct);
                    if (result?.errorCode == "0")
                    {
                        //await UpdateTokenCacheAsync(result, userData.Code);
                    }
                    return result ?? new Result_Model { errorCode = "1", message = "No response from server" };
                }
                catch (Exception ex)
                {
                    return new Result_Model
                    {
                        errorCode = "1",
                        message = ex.Message
                    };
                }
            }
        }
    }
}