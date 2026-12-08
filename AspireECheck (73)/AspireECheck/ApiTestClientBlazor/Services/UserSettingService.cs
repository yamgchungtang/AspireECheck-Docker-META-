using ApiTestClientBlazor.Common;
using Newtonsoft.Json;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// Generic per-login-user settings store, backed by NIAdminV1's AccountController.SaveUserSetting/
    /// GetUserSetting (AspNetUserTokens, LoginProvider="NIAdminV1") - the same generic "具名設定值" pair
    /// AccountController already uses for things like the custodial-signing payingBkCod/drwrAcctNo
    /// parameters. Any page needing a small per-user saved value (not big enough to deserve its own
    /// dedicated endpoint) can reuse this instead of adding another AccountController action.
    ///
    /// Calls these two endpoints with a plain HttpClient rather than the NSwag-generated swagger1Client,
    /// for the same reason CustodialSigningService does for ImportPfxToStore/SignString: OpenAPIs/
    /// swagger1.json (the NSwag codegen source - see ApiTestClientBlazor.csproj's OpenApiReference) has
    /// not been refreshed since SaveUserSetting/GetUserSetting were added to AccountController, so the
    /// generated client doesn't expose them yet.
    /// </summary>
    public class UserSettingService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<UserSettingService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;

        public UserSettingService(
            HttpClient httpClient,
            ILogger<UserSettingService> logger,
            ProtectedSessionStorageHelper helper)
        {
            _httpClient = httpClient;
            _logger = logger;
            _helper = helper;
        }

        /// <summary>讀取目前登入使用者名下，指定 name 的設定值。對應 GET api/Account/GetUserSetting。
        /// 尚未設定過時回傳空字串（不是錯誤）。</summary>
        public async Task<(string? Value, string? Error)> GetUserSettingAsync(string name)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.GetAsync($"api/Account/GetUserSetting?name={Uri.EscapeDataString(name)}");
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, FormatError(response, body));
                }

                return (UnwrapJsonString(body) ?? "", null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetUserSettingAsync({Name}) failed", name);
                return (null, ex.Message);
            }
        }

        /// <summary>將 value 存入目前登入使用者名下的 name 設定值。對應 POST api/Account/SaveUserSetting。</summary>
        public async Task<(bool Success, string? Error)> SaveUserSettingAsync(string name, string value)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                string url = $"api/Account/SaveUserSetting?name={Uri.EscapeDataString(name)}";
                var response = await _httpClient.PostAsJsonAsync(url, value);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, FormatError(response, body));
                }

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SaveUserSettingAsync({Name}) failed", name);
                return (false, ex.Message);
            }
        }

        private static string? UnwrapJsonString(string? body)
        {
            if (string.IsNullOrEmpty(body)) return body;

            try
            {
                return JsonConvert.DeserializeObject<string>(body);
            }
            catch
            {
                return body;
            }
        }

        private static string FormatError(HttpResponseMessage response, string? body)
        {
            string? unwrapped = UnwrapJsonString(body);
            if (!string.IsNullOrEmpty(unwrapped))
            {
                return unwrapped;
            }

            return $"HTTP {(int)response.StatusCode} ({response.StatusCode})" +
                (string.IsNullOrEmpty(body) ? "" : $"：{body}");
        }
    }
}
