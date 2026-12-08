using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Common;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.OutputModels;

namespace NIECheck.Common
{
    /// <summary>
    /// On-demand ("reactive") refresh of a single bank's cached JWT, used as SendHttpRequestAsync's
    /// refreshTokenAsync delegate (via SignedDataHelper) when an outbound call to that bank comes back 401.
    ///
    /// This is deliberately separate from TokenRefreshBackgroundService (NIECheck.Common), which does the
    /// same underlying work - POST {bank.WebIP}/api/Login/RefreshToken with the cached AccessToken/
    /// RefreshToken, cache the result back into NIDictionary("JWT"+code, ...) - but on a 60-second sweep over
    /// every registered bank, and only when that bank's own cached RefreshTokenExpirationString says the
    /// refresh token itself has already expired. That's the right policy for a periodic background keep-
    /// alive; it is NOT the right policy for "a call to this one bank just got 401'd, get it a usable token
    /// right now" - a reactive refresh needs to run immediately regardless of what the cached expiry claims
    /// (the cached access token is already proven unusable by the 401), and only for the one bank that
    /// actually failed, not all of them.
    /// </summary>
    public class BankTokenRefreshService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly SignedDataService _signedDataService;
        private readonly INIDictionaryService _dictionaryService;
        private readonly ILogger<BankTokenRefreshService> _logger;

        public BankTokenRefreshService(
            IServiceScopeFactory scopeFactory,
            SignedDataService signedDataService,
            INIDictionaryService dictionaryService,
            ILogger<BankTokenRefreshService> logger)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _signedDataService = signedDataService ?? throw new ArgumentNullException(nameof(signedDataService));
            _dictionaryService = dictionaryService ?? throw new ArgumentNullException(nameof(dictionaryService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Refreshes the cached JWT for one bank (identified by its full BankInfoDB.Code, e.g. "0170089" -
        /// the same 7-digit code carried as destID on outbound requests, and the same code
        /// AdministrationExController's login flow and TokenRefreshBackgroundService both key
        /// NIDictionary("JWT"+code, ...) by). Always attempts the refresh - no "skip if not yet expired"
        /// gate, since a caller only reaches for this after already getting a 401 with the cached token.
        /// </summary>
        public async Task<RefreshResult_Model> RefreshTokenAsync(string code, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return new RefreshResult_Model { errorCode = "1", message = "Bank code is required." };
            }
            NIECheckCommon.Models.BankInfoDB? bank;
            await using (var scope = _scopeFactory.CreateAsyncScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
                bank = await context.BankInfoDBs.FirstOrDefaultAsync(b => b.Code == code, ct);
            }
            if (bank is null || string.IsNullOrWhiteSpace(bank.WebIP))
            {
                _logger.LogWarning("BankTokenRefreshService: bank {Code} not found or has no WebIP - cannot refresh.", code);
                return new RefreshResult_Model { errorCode = "1", message = $"Bank '{code}' not found or has no WebIP configured." };
            }

            string fullUrl = $"{bank.WebIP}/api/Login/RefreshToken";

            var tokenModel = new TokenModel
            {
                AccessToken = await _dictionaryService.HGET("JWT" + code.Substring(0,3), "Token") ?? string.Empty,
                RefreshToken = await _dictionaryService.HGET("JWT" + code.Substring(0, 3), "RefreshToken") ?? string.Empty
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
                        await _dictionaryService.HSET("JWT" + code.Substring(0, 3), item.Key, item.Value);
                    }

                    _logger.LogInformation("BankTokenRefreshService: bank {Code} token refreshed successfully.", code);
                }
                else
                {
                    _logger.LogWarning("BankTokenRefreshService: bank {Code} refresh failed. errorCode={ErrorCode}, message={Message}",
                        code, result?.errorCode, result?.message);
                }

                return result ?? new RefreshResult_Model { errorCode = "1", message = "No response from server" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BankTokenRefreshService: bank {Code} refresh exception.", code);
                return new RefreshResult_Model { errorCode = "1", message = ex.Message };
            }
        }
    }
}
