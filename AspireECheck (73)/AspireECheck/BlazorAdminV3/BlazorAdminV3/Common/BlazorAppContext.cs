using BlazorAdminV3.Services;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Newtonsoft.Json;
using System.Net.Http.Headers;

namespace BlazorAdminV3.Common
{
    public class BlazorAppContext
    {
        public string? CurrentUserIP { get; set; } = string.Empty;
        public int? CurrentUserPort { get; set; } = 0;
        public string? Token { get; set; } = string.Empty;
        public string? UserName { get; set; } = string.Empty;
        public string? UserID { get; set; } = string.Empty;
        public string? UName { get; set; } = string.Empty;
        public string? UserBranchID { get; set; } = string.Empty;
        public string? UserGroup { get; set; } = string.Empty;
        public string? LastLogin { get; set; } = string.Empty;

        public string accessToken { get; set; } = string.Empty;
        public string refreshToken { get; set; } = string.Empty;
        public string expirationString { get; set; } = string.Empty;


        public string[]? UserGroupArray { get; set; }
        public string[]? UserClaimArray { get; set; }

        public List<PanelBarItemModel> PanelBarItems { get; set; }
        public IEnumerable<object> ExpandedItems { get; set; } = new List<object>();

    }

    public class ProtectedSessionStorageHelper
    {
        private readonly ProtectedSessionStorage _protectedSessionStore;

        private readonly DictionaryService _dic;

        private readonly ILogger<ProtectedSessionStorageHelper> _logger;
        //private readonly HttpClient _httpClient;
        public ProtectedSessionStorageHelper(
          //HttpClient httpClient,
          ProtectedSessionStorage protectedSessionStore,
          DictionaryService dic,
          ILogger<ProtectedSessionStorageHelper> logger)
        {
            //_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _dic = dic;
            _protectedSessionStore = protectedSessionStore ?? throw new ArgumentNullException(nameof(protectedSessionStore));
        }
               
        public ProtectedSessionStorage Session => _protectedSessionStore;
        //public HttpClient HttpClient => _httpClient;
        

        /// <summary>
        /// 从 Session 获取认证 Token 并设置 HTTP 请求标头
        /// </summary>
        /// <returns>成功返回 BlazorAppContext，失败返回 null</returns>
        public async Task<BlazorAppContext?> SetAuthorizationHeaderAsync(HttpClient _httpClient)
        {
            try
            {
                var result = await _protectedSessionStore.GetAsync<string>("BlazorAppContext");

                var contextJson = result.Success ? result.Value : null;
                if (string.IsNullOrEmpty(contextJson))
                {
                    _logger.LogWarning("BlazorAppContext not found in session");
                    return null;
                }

                var blazorAppContext = JsonConvert.DeserializeObject<BlazorAppContext>(contextJson);
                if (blazorAppContext?.Token == null)
                {
                    _logger.LogWarning("Invalid BlazorAppContext or Token is null");
                    return null;
                }

                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", blazorAppContext.Token);

                _logger.LogDebug("Authorization header set for user: {UserName}", blazorAppContext.UserName);
                return blazorAppContext;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting authorization header");
                return null;
            }
        }

        public async Task<bool?> SetNIBankECheckAuthorizationHeaderAsync(HttpClient _httpClient)
        {
            try
            {
                var tokens = await _dic.GetTokenNIBankECheckAsync(); // 确保获取到最新的 Token

                // BUGFIX: GetTokenNIBankECheckAsync() always returns a populated Dictionary (with possibly-
                // null values inside), never null itself, so the old `tokens == null` check never actually
                // caught the real "not logged in yet" case - it fell through and did
                // new AuthenticationHeaderValue("Bearer", tokens["Token"]) with a null/empty token, which
                // renders as a bare "Bearer" header (no token at all). That reached NIBankECheck's own
                // JwtMiddleware, which (before its own fix) crashed the entire request with an unhandled
                // 500 trying to parse "Bearer" as a JWT. Even after that server-side fix, sending a header
                // that can never authenticate anything and then claiming success (returning true) below was
                // misleading. Check the actual token value and report failure honestly instead.
                if (tokens == null || string.IsNullOrEmpty(tokens.GetValueOrDefault("Token")))
                {
                    _logger.LogWarning("NIBankECheck token not available in cache - not logged in yet (or cache empty). Not setting Authorization header.");
                    return false;
                }

                _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", tokens["Token"]);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting authorization header");
                return false;
            }
        }


        public async Task<bool?> SetNIECheckAuthorizationHeaderAsync(HttpClient _httpClient)
        {
            try
            {
                var tokens = await _dic.GetTokenNIECheckAsync(); // 确保获取到最新的 Token

                // See SetNIBankECheckAuthorizationHeaderAsync's comment - same fix, same reasoning.
                if (tokens == null || string.IsNullOrEmpty(tokens.GetValueOrDefault("Token")))
                {
                    _logger.LogWarning("NIECheck token not available in cache - not logged in yet (or cache empty). Not setting Authorization header.");
                    return false;
                }

                _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", tokens["Token"]);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting authorization header");
                return false;
            }
        }

        

    }

    public class PanelBarItemModel //20250305_博士
    {
        public string? Id { get; set; } // Unique identifier (optional)
        //-----
        public string? ParentId { get; set; } // Unique identifier (optional)
        //----------
        public string? Icon { get; set; } // Telerik icon (Blazor)
        public string Text { get; set; } = string.Empty; // Display text
        public string? Url { get; set; } // Navigation URL
        public string? ImageUrl { get; set; } // URL of an image icon
        public string? Content { get; set; } // Custom HTML content
        //----------
        public bool Disabled { get; set; } = false; // Disable the item
        public bool Expanded { get; set; } = false; // Expand item by default
        public bool Selected { get; set; } = false; // Select the item by default
        public bool HasChildren { get; set; } = false; // 20250305_David
        //----------
        public string? SpriteCssClass { get; set; } // Custom CSS class for icons
        //----------
        public List<PanelBarItemModel> Items { get; set; } // Child items (sub-items)

        public string Href { get; set; }
    }
}
