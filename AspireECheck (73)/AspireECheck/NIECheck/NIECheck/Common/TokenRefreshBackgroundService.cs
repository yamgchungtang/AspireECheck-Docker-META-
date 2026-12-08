using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.OutputModels;

namespace NIECheck.Common
{
    public class TokenRefreshBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<TokenRefreshBackgroundService> _logger;
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);

        public TokenRefreshBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<TokenRefreshBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RefreshAllTokensAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "TokenRefreshBackgroundService 執行發生錯誤。");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }

        private async Task RefreshAllTokensAsync(CancellationToken stoppingToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
            var signedDataService = scope.ServiceProvider.GetRequiredService<SignedDataService>();
            var dictionaryService = scope.ServiceProvider.GetRequiredService<INIDictionaryService>();

            var banks = await context.BankInfoDBs.Where(e=>e.Code.EndsWith("9999")).ToListAsync(stoppingToken);
            foreach (var bank in banks)
            {
                if (stoppingToken.IsCancellationRequested) break;
                await RefreshTokenAsync(bank.Code, context, signedDataService, dictionaryService);
            }
        }

        private async Task RefreshTokenAsync(
            string code,
            Identity_DbContext context,
            SignedDataService signedDataService,
            INIDictionaryService dictionaryService)
        {
            try
            {
                var bankData = await context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == code);
                if (bankData == null) return;

                string fullUrl = $"{bankData.WebIP}/api/Login/RefreshToken";

                var tokenModel = new TokenModel
                {
                    AccessToken = await dictionaryService.HGET("JWT" + code.Substring(0,3), "Token") ?? string.Empty,
                    RefreshToken = await dictionaryService.HGET("JWT" + code.Substring(0, 3), "RefreshToken") ?? string.Empty
                };

                // NOTE: was HGET("NIECheckIP", ...) - wrong volume (that's NIBankECheck's own outbound-identity
                // cache). This service caches each bank's token under "JWT"+code, same as the two lines above,
                // so the expiration check must read from the same key or it will never find a valid value and
                // will always warn-and-skip.
                var refreshTokenExpirationString = await dictionaryService.HGET("JWT" + code.Substring(0, 3) ,"RefreshTokenExpirationString") ?? string.Empty;

                if (!DateTimeOffset.TryParseExact(
                        refreshTokenExpirationString,
                        "yyyyMMddHHmmssfff",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeLocal,
                        out var dtExpire))
                {
                    _logger.LogWarning("銀行 {Code}：RefreshTokenExpirationString 格式無效。", code);
                    return;
                }

                if (dtExpire > DateTimeOffset.Now)
                {
                    _logger.LogInformation("銀行 {Code}：Refresh token 尚未過期，跳過。", code);
                    return;
                }

                var result = await signedDataService.PostToUrlAsync<TokenModel, RefreshResult_Model>(fullUrl, tokenModel);
                if (result?.errorCode == "0")
                {
                    var cacheData = new Dictionary<string, string?>
                    {
                        { "Token", result.token },
                        { "RefreshToken", result.refreshToken },
                        { "RefreshTokenExpirationString", result.expirationString }
                    };
                    foreach (var item in cacheData)
                        await dictionaryService.HSET("JWT" + code.Substring(0, 3), item.Key, item.Value);

                    _logger.LogInformation("銀行 {Code}：Token 更新成功。", code);
                }
                else
                {
                    _logger.LogWarning("銀行 {Code}：Token 更新失敗 - {Message}", code, result?.message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "銀行 {Code}：更新 Token 時發生錯誤。", code);
            }
        }
    }
}