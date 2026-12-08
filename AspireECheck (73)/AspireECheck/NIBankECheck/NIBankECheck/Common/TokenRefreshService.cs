using Microsoft.Extensions.Logging;
using NIBankECheck.Common;
using NIECheckCommon.Common;
using NIGateV3._1.Common;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.OutputModels;

namespace NIBankECheck.Common
{
    public class TokenRefreshService
    {
        private readonly SignedDataService _signedDataService;
        private readonly INIDictionaryService _dictionaryService;
        private readonly IYTBConfig _config;
        private readonly ILogger<TokenRefreshService> _logger;

        public TokenRefreshService(
            SignedDataService signedDataService,
            INIDictionaryService dictionaryService,
            IYTBConfig config,
            ILogger<TokenRefreshService> logger)
        {
            _signedDataService = signedDataService;
            _dictionaryService = dictionaryService;
            _config = config;
            _logger = logger;
        }

        public async Task<RefreshResult_Model> RefreshTokenAsync()
        {
            string baseUrl = _config["NIECheckIP"];
            string fullUrl = $"{baseUrl}/api/Login/RefreshToken";

            var tokenModel = new TokenModel
            {
                AccessToken = await _dictionaryService.HGET("NIECheckIP", "Token") ?? string.Empty,
                RefreshToken = await _dictionaryService.HGET("NIECheckIP", "RefreshToken") ?? string.Empty
            };

            try
            {
                var result = await _signedDataService.PostToUrlAsync<TokenModel, RefreshResult_Model>(fullUrl, tokenModel);

                if (result?.errorCode == "0")
                {
                    var cacheData = new Dictionary<string, string?>
                    {
                        { "Token", result.token },
                        { "RefreshToken", result.refreshToken },
                        { "RefreshTokenExpirationString", result.expirationString }
                    };

                    foreach (var item in cacheData)
                    {
                        await _dictionaryService.HSET("NIECheckIP", item.Key, item.Value);
                    }

                    _logger.LogInformation("RefreshToken success.");
                }
                else
                {
                    _logger.LogWarning("RefreshToken failed. errorCode={ErrorCode}, message={Message}", result?.errorCode, result?.message);
                }

                return result ?? new RefreshResult_Model
                {
                    errorCode = "1",
                    message = "No response from server"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RefreshToken exception.");
                return new RefreshResult_Model
                {
                    errorCode = "1",
                    message = ex.Message
                };
            }
        }
    }
}
