using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Newtonsoft.Json;
using System.Net.Http.Headers;

namespace ApiTestClientBlazor.Common
{
    /// <summary>
    /// Per-session login state, JSON-serialized into ProtectedSessionStorage under the key
    /// "BlazorAppContext" - same storage key and shape convention as BlazorAdminV3.Common.BlazorAppContext,
    /// trimmed to the fields this project's pages actually use.
    /// </summary>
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

        public string[]? UserGroupArray { get; set; }
        public string[]? UserClaimArray { get; set; }
    }

    /// <summary>
    /// Flat navigation-tree node used by NavMenu's TelerikPanelBar/TelerikTreeView rendering - ported
    /// from BlazorAdminV3.Common.BlazorAppContext.PanelBarItemModel (same shape, same source project's
    /// NavMenu design).
    /// </summary>
    public class PanelBarItemModel
    {
        public string? Id { get; set; }
        public string? ParentId { get; set; }
        public string? Icon { get; set; }
        public string Text { get; set; } = string.Empty;
        public string? Url { get; set; }
        public string? ImageUrl { get; set; }
        public string? Content { get; set; }
        public bool Disabled { get; set; } = false;
        public bool Expanded { get; set; } = false;
        public bool Selected { get; set; } = false;
        public bool HasChildren { get; set; } = false;
        public string? SpriteCssClass { get; set; }
        public List<PanelBarItemModel> Items { get; set; } = new();
        public string? Href { get; set; }
    }

    /// <summary>
    /// Restores BlazorAppContext from ProtectedSessionStorage and puts its Token on an HttpClient as a
    /// Bearer Authorization header. Mirrors BlazorAdminV3.Common.ProtectedSessionStorageHelper, minus the
    /// NIBankECheck-specific helper (not needed - this project only talks to NIAdminV1).
    /// </summary>
    public class ProtectedSessionStorageHelper
    {
        private readonly ProtectedSessionStorage _protectedSessionStore;
        private readonly ILogger<ProtectedSessionStorageHelper> _logger;

        public ProtectedSessionStorageHelper(
            ProtectedSessionStorage protectedSessionStore,
            ILogger<ProtectedSessionStorageHelper> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _protectedSessionStore = protectedSessionStore ?? throw new ArgumentNullException(nameof(protectedSessionStore));
        }

        public ProtectedSessionStorage Session => _protectedSessionStore;

        public async Task<BlazorAppContext?> SetAuthorizationHeaderAsync(HttpClient httpClient)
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

                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", blazorAppContext.Token);

                return blazorAppContext;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting authorization header");
                return null;
            }
        }

        /// <summary>
        /// Reads just the current login's username from ProtectedSessionStorage, without touching any
        /// HttpClient's Authorization header - for callers that need this app's own login identity but
        /// NOT NIAdminV1's bearer token (e.g. NIBankECheckQueryService's "actor" header on NIBankECheck
        /// calls, which must keep carrying the separate NIBankECheck bearer token on the same HttpClient,
        /// never this app's own BlazorAppContext.Token).
        /// </summary>
        public async Task<string?> GetCurrentUserNameAsync()
        {
            try
            {
                var result = await _protectedSessionStore.GetAsync<string>("BlazorAppContext");

                var contextJson = result.Success ? result.Value : null;
                if (string.IsNullOrEmpty(contextJson))
                {
                    return null;
                }

                var blazorAppContext = JsonConvert.DeserializeObject<BlazorAppContext>(contextJson);
                return blazorAppContext?.UserName;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading current user name");
                return null;
            }
        }
    }
}
