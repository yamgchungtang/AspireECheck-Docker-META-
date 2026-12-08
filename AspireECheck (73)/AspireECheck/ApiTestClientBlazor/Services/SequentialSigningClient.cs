using ApiTestClientBlazor.Common;
using Newtonsoft.Json;
using System.Text;

namespace ApiTestClientBlazor.Services
{
    // ---- DTOs mirroring NIAdminV1's SequentialSigningService / controllers (Newtonsoft is used on purpose:
    // NIAdminV1 serialises with System.Text.Json ReferenceHandler.Preserve, which Json.NET understands). ----
    public class SigningStepInfo
    {
        public int Order { get; set; }
        public string SignerUserId { get; set; } = "";
        public string? SignerUserName { get; set; }
        public string? RoleLabel { get; set; }
        public decimal? AmountLimit { get; set; }
        public string Status { get; set; } = "";
        public DateTimeOffset? ActedAt { get; set; }
        public string? DeclineReason { get; set; }
    }

    public class SigningEventInfo
    {
        public DateTimeOffset At { get; set; }
        public string? ActorUserId { get; set; }
        public string Action { get; set; } = "";
        public string? Detail { get; set; }
    }

    public class SigningRequestInfo
    {
        public Guid Id { get; set; }
        public long OrganizationId { get; set; }
        public string OrganizationName { get; set; } = "";
        public string PayingBkCod { get; set; } = "";
        public string DrwrAcctNo { get; set; } = "";
        public string? CheckNo { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "";
        public string? StatusDisplay { get; set; }
        public int NextStepIndex { get; set; }
        public bool IsMyTurn { get; set; }
        public string InitiatedByUserId { get; set; } = "";
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public List<SigningStepInfo> Steps { get; set; } = new();
        public string? PayloadJson { get; set; }
        public string? ToBeSign { get; set; }
        /// <summary>Only set by Detail, once Status is "SubmitFailed": the bank hand-off's own failure text.</summary>
        public string? SubmitResult { get; set; }
        /// <summary>Only set by Detail: the full timeline, oldest first.</summary>
        public List<SigningEventInfo> Events { get; set; } = new();
    }

    public class OrgAccountInfo { public string PayingBkCod { get; set; } = ""; public string DrwrAcctNo { get; set; } = ""; }

    public class MyOrganizationInfo
    {
        public long OrganizationId { get; set; }
        public string OrgCode { get; set; } = "";
        public string Name { get; set; } = "";
        public string? RoleLabel { get; set; }
        public decimal? AmountLimit { get; set; }
        public bool CanInitiate { get; set; }
        public List<OrgAccountInfo> Accounts { get; set; } = new();
    }

    public class RosterMemberInfo
    {
        public string UserId { get; set; } = "";
        public string? UserName { get; set; }
        public string? RoleLabel { get; set; }
        public decimal? AmountLimit { get; set; }
        public bool CanInitiate { get; set; }
        public int? DefaultOrder { get; set; }
    }

    public class NotificationInfo
    {
        public long Id { get; set; }
        public string Type { get; set; } = "";
        public string Title { get; set; } = "";
        public string? Body { get; set; }
        public Guid? SigningRequestId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? ReadAt { get; set; }
    }

    // ---- Organization administration (OrganizationController). Separate from MyOrganizationInfo/
    // RosterMemberInfo above: those cover orgs/rosters as seen by a SIGNER, these cover the admin's
    // own view (OrganizationController.MyAdminOrganizations) - the org's admin account is deliberately
    // not also a signer, so it needs its own shape to see what it manages. ----
    public class AdminOrgAccountInfo { public long Id { get; set; } public string PayingBkCod { get; set; } = ""; public string DrwrAcctNo { get; set; } = ""; }

    public class AdminOrgSignerInfo
    {
        public string UserId { get; set; } = "";
        public string? UserName { get; set; }
        public string? RoleLabel { get; set; }
        public decimal? AmountLimit { get; set; }
        public bool CanInitiate { get; set; }
        public int? DefaultOrder { get; set; }
    }

    public class AdminOrganizationInfo
    {
        public long Id { get; set; }
        public string OrgCode { get; set; } = "";
        public string Name { get; set; } = "";
        public List<AdminOrgAccountInfo> Accounts { get; set; } = new();
        public List<AdminOrgSignerInfo> Signers { get; set; } = new();
    }

    public class CreatedOrganizationInfo
    {
        public long Id { get; set; }
        public string OrgCode { get; set; } = "";
        public string Name { get; set; } = "";
    }

    /// <summary>HTTP client for NIAdminV1's SequentialSigning / Organization / Notification controllers.
    /// Same backend + config key ("NIAdminV1") as CustodialSigningService.</summary>
    public class SequentialSigningClient
    {
        private readonly HttpClient _http;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly ILogger<SequentialSigningClient> _log;
        private readonly IConfiguration _cfg;

        public SequentialSigningClient(HttpClient http, ProtectedSessionStorageHelper helper,
            ILogger<SequentialSigningClient> log, IConfiguration cfg)
        { _http = http; _helper = helper; _log = log; _cfg = cfg; }

        /// <summary>Hub URL + the caller's JWT, for the SignalR connection.</summary>
        public async Task<(string HubUrl, string? Token)> GetHubInfoAsync()
        {
            var ctx = await _helper.SetAuthorizationHeaderAsync(_http);
            string baseUrl = (_cfg.GetValue<string>("NIAdminV1") ?? "https://localhost:7130").TrimEnd('/');
            return (baseUrl + "/hubs/signing", ctx?.Token);
        }

        private async Task<(T? Value, string? Error)> SendAsync<T>(HttpMethod method, string url, object? body = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_http);
            try
            {
                using var req = new HttpRequestMessage(method, url);
                if (body != null) req.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
                using var resp = await _http.SendAsync(req);
                string text = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode)
                    return (default, $"{(int)resp.StatusCode} {resp.ReasonPhrase}：{text.Trim('"')}");
                if (typeof(T) == typeof(string)) return ((T)(object)text, null);
                return (string.IsNullOrWhiteSpace(text) ? default : JsonConvert.DeserializeObject<T>(text), null);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "{Method} {Url} failed", method, url);
                return (default, ex.Message);
            }
        }

        public Task<(List<MyOrganizationInfo>? Value, string? Error)> MyOrganizationsAsync() =>
            SendAsync<List<MyOrganizationInfo>>(HttpMethod.Get, "api/SequentialSigning/MyOrganizations");

        public Task<(List<RosterMemberInfo>? Value, string? Error)> RosterAsync(long organizationId) =>
            SendAsync<List<RosterMemberInfo>>(HttpMethod.Get, $"api/SequentialSigning/OrganizationRoster?organizationId={organizationId}");

        public Task<(SigningRequestInfo? Value, string? Error)> CreateAsync(long organizationId,
            ECheck.Models.API01.UserSignedSignaturePayload payload, ECheck.Models.API01.UserUnsignedData unsigned, List<string>? signerUserIds)
            => SendAsync<SigningRequestInfo>(HttpMethod.Post, "api/SequentialSigning/Create",
                new { OrganizationId = organizationId, SignedPayload = payload, UserUnsignedData = unsigned, SignerUserIds = signerUserIds });

        public Task<(List<SigningRequestInfo>? Value, string? Error)> InboxAsync(bool onlyMyTurn) =>
            SendAsync<List<SigningRequestInfo>>(HttpMethod.Get, $"api/SequentialSigning/Inbox?onlyMyTurn={onlyMyTurn.ToString().ToLowerInvariant()}");

        /// <summary>組織管理帳號查詢本組織全部簽署申請歷史紀錄（「簽署紀錄查詢」頁面）。所有篩選條件皆可省略
        /// （null＝不篩選）。對應 NIAdminV1 的 api/SequentialSigning/Search，只有該組織的管理帳號可以呼叫。</summary>
        public Task<(List<SigningRequestInfo>? Value, string? Error)> SearchSigningRequestsAsync(long organizationId,
                string? status = null, string? checkNo = null, string? signerUserName = null,
                DateTimeOffset? createdFrom = null, DateTimeOffset? createdTo = null)
        {
            var qs = new List<string> { $"organizationId={organizationId}" };
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
            if (!string.IsNullOrWhiteSpace(checkNo)) qs.Add($"checkNo={Uri.EscapeDataString(checkNo)}");
            if (!string.IsNullOrWhiteSpace(signerUserName)) qs.Add($"signerUserName={Uri.EscapeDataString(signerUserName)}");
            if (createdFrom.HasValue) qs.Add($"createdFrom={Uri.EscapeDataString(createdFrom.Value.ToString("O"))}");
            if (createdTo.HasValue) qs.Add($"createdTo={Uri.EscapeDataString(createdTo.Value.ToString("O"))}");
            return SendAsync<List<SigningRequestInfo>>(HttpMethod.Get, "api/SequentialSigning/Search?" + string.Join("&", qs));
        }

        /// <summary>單筆簽署申請的稽核包 (ZIP)，base64 編碼回傳給呼叫端再透過 downloadBase64File
        /// (wwwroot/js/download.js) 觸發瀏覽器下載 - 這條路徑回的是原始位元組而非 JSON，所以不走
        /// SendAsync&lt;T&gt;，直接讀 HttpContent 的 bytes + Content-Disposition 檔名。</summary>
        public async Task<(string? Base64, string? FileName, string? Error)> DownloadAuditPacketAsync(Guid id)
        {
            await _helper.SetAuthorizationHeaderAsync(_http);
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/SequentialSigning/ExportAuditPacket?id={id}");
                using var resp = await _http.SendAsync(req);
                if (!resp.IsSuccessStatusCode)
                {
                    var text = await resp.Content.ReadAsStringAsync();
                    return (null, null, $"{(int)resp.StatusCode} {resp.ReasonPhrase}：{text.Trim('"')}");
                }
                var bytes = await resp.Content.ReadAsByteArrayAsync();
                var fileName = resp.Content.Headers.ContentDisposition?.FileNameStar
                    ?? resp.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                    ?? $"audit_{id}.zip";
                return (Convert.ToBase64String(bytes), fileName, null);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "DownloadAuditPacket {Id} failed", id);
                return (null, null, ex.Message);
            }
        }

        /// <summary>同 DownloadAuditPacketAsync，但一次下載目前「簽署紀錄查詢」篩選條件下符合的全部
        /// 紀錄，合併成一個 ZIP - 篩選參數語意與 SearchSigningRequestsAsync 完全相同。</summary>
        public async Task<(string? Base64, string? FileName, string? Error)> DownloadAuditPacketsBulkAsync(long organizationId,
            string? status = null, string? checkNo = null, string? signerUserName = null,
            DateTimeOffset? createdFrom = null, DateTimeOffset? createdTo = null)
        {
            var qs = new List<string> { $"organizationId={organizationId}" };
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
            if (!string.IsNullOrWhiteSpace(checkNo)) qs.Add($"checkNo={Uri.EscapeDataString(checkNo)}");
            if (!string.IsNullOrWhiteSpace(signerUserName)) qs.Add($"signerUserName={Uri.EscapeDataString(signerUserName)}");
            if (createdFrom.HasValue) qs.Add($"createdFrom={Uri.EscapeDataString(createdFrom.Value.ToString("O"))}");
            if (createdTo.HasValue) qs.Add($"createdTo={Uri.EscapeDataString(createdTo.Value.ToString("O"))}");

            await _helper.SetAuthorizationHeaderAsync(_http);
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, "api/SequentialSigning/ExportAuditPacketsBulk?" + string.Join("&", qs));
                using var resp = await _http.SendAsync(req);
                if (!resp.IsSuccessStatusCode)
                {
                    var text = await resp.Content.ReadAsStringAsync();
                    return (null, null, $"{(int)resp.StatusCode} {resp.ReasonPhrase}：{text.Trim('"')}");
                }
                var bytes = await resp.Content.ReadAsByteArrayAsync();
                var fileName = resp.Content.Headers.ContentDisposition?.FileNameStar
                    ?? resp.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                    ?? $"audit_bulk_{organizationId}.zip";
                return (Convert.ToBase64String(bytes), fileName, null);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "DownloadAuditPacketsBulk org={OrgId} failed", organizationId);
                return (null, null, ex.Message);
            }
        }

        public Task<(SigningRequestInfo? Value, string? Error)> DetailAsync(Guid id) =>
            SendAsync<SigningRequestInfo>(HttpMethod.Get, $"api/SequentialSigning/Detail?id={id}");

        public Task<(SigningRequestInfo? Value, string? Error)> SignAsync(Guid id, Guid? intentId) =>
            SendAsync<SigningRequestInfo>(HttpMethod.Post, $"api/SequentialSigning/Sign?id={id}", new { IntentId = intentId });

        public Task<(SigningRequestInfo? Value, string? Error)> DeclineAsync(Guid id, string? reason) =>
            SendAsync<SigningRequestInfo>(HttpMethod.Post, $"api/SequentialSigning/Decline?id={id}", new { Reason = reason });

        public Task<(SigningRequestInfo? Value, string? Error)> CancelAsync(Guid id) =>
            SendAsync<SigningRequestInfo>(HttpMethod.Post, $"api/SequentialSigning/Cancel?id={id}");

        public Task<(SigningRequestInfo? Value, string? Error)> ResubmitAsync(Guid id) =>
            SendAsync<SigningRequestInfo>(HttpMethod.Post, $"api/SequentialSigning/Resubmit?id={id}");

        public Task<(List<NotificationInfo>? Value, string? Error)> NotificationsAsync(bool unreadOnly) =>
            SendAsync<List<NotificationInfo>>(HttpMethod.Get, $"api/Notification/List?unreadOnly={unreadOnly.ToString().ToLowerInvariant()}");

        public Task<(string? Value, string? Error)> MarkReadAsync(List<long> ids) =>
            SendAsync<string>(HttpMethod.Post, "api/Notification/MarkRead", ids);

        // ---- Organization administration (OrganizationController) ----

        public Task<(List<AdminOrganizationInfo>? Value, string? Error)> MyAdminOrganizationsAsync() =>
            SendAsync<List<AdminOrganizationInfo>>(HttpMethod.Get, "api/Organization/MyAdminOrganizations");

        /// <summary>Requires the caller to hold the platform role named by
        /// "SequentialSigning:PlatformAdminRole" (default "Admin") - NIAdminV1 returns 403 otherwise.</summary>
        public Task<(CreatedOrganizationInfo? Value, string? Error)> CreateOrganizationAsync(string orgCode, string name, string orgUserName) =>
            SendAsync<CreatedOrganizationInfo>(HttpMethod.Post, "api/Organization/Create",
                new { OrgCode = orgCode, Name = name, OrgUserName = orgUserName });

        public Task<(string? Value, string? Error)> AddOrgAccountAsync(long organizationId, string payingBkCod, string drwrAcctNo) =>
            SendAsync<string>(HttpMethod.Post, "api/Organization/AddAccount",
                new { OrganizationId = organizationId, PayingBkCod = payingBkCod, DrwrAcctNo = drwrAcctNo });

        /// <summary>Soft-removes (deactivates) one payment account from an organization. Not a hard
        /// delete - the account's history is kept and the (PayingBkCod, DrwrAcctNo) pair becomes
        /// available again via AddOrgAccountAsync, on this organization or another one.</summary>
        public Task<(string? Value, string? Error)> RemoveOrgAccountAsync(long organizationId, long accountId) =>
            SendAsync<string>(HttpMethod.Post, "api/Organization/RemoveAccount",
                new { OrganizationId = organizationId, Id = accountId });

        /// <summary>Adds or updates one roster member. Calling this again for the same UserName updates
        /// that row in place (role/limit/order/active) rather than creating a duplicate; setting
        /// isActive=false is how a member is removed from the active roster without deleting history.</summary>
        public Task<(string? Value, string? Error)> UpsertSignerAsync(long organizationId, string signerUserName,
                string? roleLabel, decimal? amountLimit, bool canInitiate, int? defaultOrder, bool isActive) =>
            SendAsync<string>(HttpMethod.Post, "api/Organization/UpsertSigner", new
            {
                OrganizationId = organizationId, SignerUserName = signerUserName, RoleLabel = roleLabel,
                AmountLimit = amountLimit, CanInitiate = canInitiate, DefaultOrder = defaultOrder, IsActive = isActive
            });
    }
}
