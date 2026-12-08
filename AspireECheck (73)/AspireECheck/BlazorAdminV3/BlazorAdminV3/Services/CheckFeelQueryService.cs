using BlazorAdminV3.Common;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 呼叫 NIECheck 的 <c>CheckDBExsController.QueryCheckFeel</c>——用 FEEL (Friendly Enough Expression
    /// Language) 布林運算式查詢 <see cref="CheckDBEx"/>，變數名稱＝CheckDBEx 的 JSON 屬性路徑。
    /// 跟同資料夾裡 <see cref="CheckQueryIssueService"/> 是同一種寫法：typed HttpClient（BaseAddress 在
    /// Program.cs 設成 NIECheck 的網址）+ ProtectedSessionStorageHelper 附加 Bearer token + 例外時記錄
    /// 並回傳空清單，不讓呼叫端的頁面掛掉。
    /// </summary>
    public class CheckFeelQueryService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<CheckFeelQueryService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;

        public CheckFeelQueryService(
            HttpClient httpClient,
            ILogger<CheckFeelQueryService> logger,
            ProtectedSessionStorageHelper helper)
        {
            _httpClient = httpClient;
            _logger = logger;
            _helper = helper;
        }

        private async Task CreateAsync()
        {
            await _helper.SetNIECheckAuthorizationHeaderAsync(_httpClient);
        }

        /// <summary>
        /// 呼叫 <c>POST /api/CheckDBExs/QueryCheckFeel?strFeel=...</c>。
        /// </summary>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝CheckDBEx 的 JSON 屬性路徑
        /// （例如 <c>"amt &gt; 1000 and checkStatus = \"Pending\""</c>）。</param>
        /// <returns>成功時回傳運算式評估為 true 的所有 CheckDBEx；失敗（包含伺服器回報 strFeel 語法有誤的
        /// 400）時記錄錯誤並回傳空清單，同時把錯誤訊息放進 <see cref="LastError"/> 讓呼叫端可以顯示。</returns>
        public string? LastError { get; private set; }

        public async Task<List<CheckDBEx>> QueryCheckFeelAsync(string strFeel)
        {
            LastError = null;
            await CreateAsync();

            try
            {
                _logger.LogInformation("QueryCheckFeel: {StrFeel}", strFeel);

                // strFeel 是純量 string 參數（後端沒加 [FromBody]），ASP.NET Core 預設從 query string 綁定，
                // 所以這裡用查詢字串傳，不是用 PostAsJsonAsync 傳整個物件當 body。
                var url = $"/api/CheckDBExs/QueryCheckFeel?strFeel={Uri.EscapeDataString(strFeel)}";
                var response = await _httpClient.PostAsync(url, content: null);

                var rawJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    // 後端在 strFeel 語法有問題、每一列都評估失敗時會回 400 附上錯誤訊息（見
                    // CheckDBExsController.QueryCheckFeel），把這個訊息帶回去給使用者，比顯示「查無資料」更有用。
                    LastError = TryExtractErrorMessage(rawJson) ?? $"HTTP {(int)response.StatusCode} {response.StatusCode}";
                    _logger.LogWarning("QueryCheckFeel failed: {Error}", LastError);
                    return new List<CheckDBEx>();
                }

                var result = JsonConvert.DeserializeObject<List<CheckDBEx>>(rawJson) ?? new List<CheckDBEx>();
                _logger.LogInformation("QueryCheckFeel 共 {Count} 筆", result.Count);
                return result;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                _logger.LogError(ex, "Error QueryCheckFeel: {StrFeel}", strFeel);
                return new List<CheckDBEx>();
            }
        }

        /// <summary>後端錯誤回應是 <c>{ "error": "...", "message": "..." }</c>（見
        /// CheckDBExsController.QueryCheckFeel 的 BadRequest 分支），把兩個欄位串起來顯示。</summary>
        private static string? TryExtractErrorMessage(string rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson)) return null;

            try
            {
                var obj = JsonConvert.DeserializeObject<Dictionary<string, string>>(rawJson);
                if (obj == null) return null;

                obj.TryGetValue("error", out var error);
                obj.TryGetValue("message", out var message);

                return string.Join(" - ", new[] { error, message } is { } parts
                    ? Array.FindAll(parts, p => !string.IsNullOrWhiteSpace(p))
                    : Array.Empty<string>());
            }
            catch
            {
                return null;
            }
        }
    }
}
