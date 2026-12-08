using ECheck.Models.API01;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIECheckCommon.Common;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Map = NIECheckCommon.Models.ECheckModelsG;

namespace NIAdminV1.Common
{
    /// <summary>Outcome of a service call: either a value or an HTTP-style failure the controller maps 1:1.</summary>
    public class SvcResult<T>
    {
        public T? Value { get; init; }
        public int Status { get; init; } = 200;
        public string? Error { get; init; }
        public bool Ok => Status is >= 200 and < 300;
        public static SvcResult<T> Success(T v) => new() { Value = v };
        public static SvcResult<T> Fail(int status, string error) => new() { Status = status, Error = error };
    }

    public class CreateSigningRequestInput
    {
        public long OrganizationId { get; set; }
        public UserSignedSignaturePayload SignedPayload { get; set; } = null!;
        public UserUnsignedData UserUnsignedData { get; set; } = null!;
        /// <summary>Explicit strict order (AspNetUsers ids). Null/empty = the organization's default order.</summary>
        public List<string>? SignerUserIds { get; set; }
        public DateTimeOffset? ExpiresAt { get; set; }
    }

    /// <summary>Filters for SearchAsync - the org-admin "簽署紀錄查詢" log search. All fields optional;
    /// an unset field is not filtered on. CheckNo/SignerUserName are substring (Contains) matches.</summary>
    public class SigningRequestSearchFilter
    {
        public SigningRequestStatus? Status { get; set; }
        public string? CheckNo { get; set; }
        public string? SignerUserName { get; set; }
        public DateTimeOffset? CreatedFrom { get; set; }
        public DateTimeOffset? CreatedTo { get; set; }
    }

    /// <summary>Bytes + filename for ExportAuditPacketAsync's ZIP result.</summary>
    public class AuditPacketResult
    {
        public byte[] ZipBytes { get; set; } = Array.Empty<byte>();
        public string FileName { get; set; } = "audit.zip";
    }

    public class SigningStepDto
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

    public class SigningEventDto
    {
        public DateTimeOffset At { get; set; }
        public string? ActorUserId { get; set; }
        public string Action { get; set; } = "";
        public string? Detail { get; set; }
    }

    public class SigningRequestDto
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
        public List<SigningStepDto> Steps { get; set; } = new();
        /// <summary>Only filled by GetDetail, and only for a user who is a step of this request.</summary>
        public string? PayloadJson { get; set; }
        /// <summary>Only filled by GetDetail, when it is this user's turn: the exact text to hand to BeginSigningIntent.</summary>
        public string? ToBeSign { get; set; }
        /// <summary>Only filled by GetDetail. Set only once Status is SubmitFailed - the bank hand-off's
        /// own response text (FinalizeAsync's "銀行回應 ..."/"最終簽章鏈驗證失敗..." messages, or a bare
        /// exception message such as a connection failure) - so a tester/org-admin can see WHY it failed
        /// without needing direct DB access to SigningRequests.SubmitResult.</summary>
        public string? SubmitResult { get; set; }
        /// <summary>Only filled by GetDetail: the full timeline (Created/Notified/Signed/Declined/
        /// Cancelled/Expired/Completed/SubmitFailed/Resubmitted), oldest first.</summary>
        public List<SigningEventDto> Events { get; set; } = new();
    }

    public interface ISigningNotifier
    {
        /// <summary>Persists the notification, pushes it over SignalR and e-mails it. Must never throw.</summary>
        Task NotifyAsync(UserNotification n);
    }

    /// <summary>
    /// Sequential signing for organization check accounts. Pending items live here (NIAdminV1) next to
    /// the identities and certificate bindings. Each signature is hash-chained to the previous one
    /// (ChainedPkcs7Signer) and each signer's amount limit is enforced at creation and at signing time.
    /// </summary>
    public class SequentialSigningService
    {
        private readonly Identity_DbContext _db;
        private readonly UserManager<Custom_IdentityUser> _users;
        private readonly ISigningNotifier _notifier;
        private readonly IHttpClientFactory _http;
        private readonly ILogger<SequentialSigningService> _log;
        private readonly INIDictionaryService _dictionaryService;

        /// <summary>Same NIDictionary volume/field ApiTestClientBlazor's NIBankECheckQueryService
        /// (EnsureTokenAsync) and the WPF app's PersistNIBankECheckTokensAsync already read/write -
        /// one shared NIBankECheck access token, persisted here (NIAdminV1 hosts NIDictionary) by
        /// whichever of those already logged into NIBankECheck. FinalizeAsync below reads it directly
        /// via _dictionaryService instead of going through NIAdminV1's own HTTP API (HGETAsync), since
        /// this code already runs inside NIAdminV1.</summary>
        private const string BankECheckDictVolumn = "NIBankECheckIP";

        private static readonly JsonSerializerSettings _json = new()
        {
            Formatting = Formatting.None,
            NullValueHandling = NullValueHandling.Ignore,
            ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
        };

        public SequentialSigningService(Identity_DbContext db, UserManager<Custom_IdentityUser> users,
            ISigningNotifier notifier, IHttpClientFactory http, ILogger<SequentialSigningService> log,
            INIDictionaryService dictionaryService)
        {
            _db = db; _users = users; _notifier = notifier; _http = http; _log = log;
            _dictionaryService = dictionaryService;
        }

        // ------------------------------------------------------------------ create
        public async Task<SvcResult<SigningRequestDto>> CreateAsync(Custom_IdentityUser initiator, CreateSigningRequestInput input)
        {
            var org = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == input.OrganizationId && o.IsActive);
            if (org == null) return SvcResult<SigningRequestDto>.Fail(404, "找不到組織。");

            var me = await _db.OrganizationSigners.FirstOrDefaultAsync(s =>
                s.OrganizationId == org.Id && s.UserId == initiator.Id && s.IsActive);
            if (me == null || !me.CanInitiate)
                return SvcResult<SigningRequestDto>.Fail(403, "您不是此組織可發起簽署的成員。");

            var cbi = input.SignedPayload?.checkBaseInfo;
            if (cbi == null) return SvcResult<SigningRequestDto>.Fail(400, "缺少 checkBaseInfo。");
            bool ownsAccount = await _db.OrganizationAccounts.AnyAsync(a =>
                a.OrganizationId == org.Id && a.IsActive && a.PayingBkCod == cbi.payingBkCod && a.DrwrAcctNo == cbi.drwrAcctNo);
            if (!ownsAccount) return SvcResult<SigningRequestDto>.Fail(403, "此付款帳號不屬於該組織。");
            if (cbi.amt <= 0) return SvcResult<SigningRequestDto>.Fail(400, "金額必須大於 0。");

            // Resolve the strict order.
            var members = _db.OrganizationSigners.Where(s => s.OrganizationId == org.Id && s.IsActive);
            List<OrganizationSigner> chain;
            if (input.SignerUserIds is { Count: > 0 })
            {
                if (input.SignerUserIds.Distinct().Count() != input.SignerUserIds.Count)
                    return SvcResult<SigningRequestDto>.Fail(400, "簽署順序中同一人不可重複。");
                var found = await members.Where(s => input.SignerUserIds.Contains(s.UserId)).ToListAsync();
                if (found.Count != input.SignerUserIds.Count)
                    return SvcResult<SigningRequestDto>.Fail(400, "簽署順序含有非此組織成員或已停用者。");
                chain = input.SignerUserIds.Select(id => found.First(f => f.UserId == id)).ToList();
            }
            else
            {
                chain = await members.Where(s => s.DefaultOrder != null).OrderBy(s => s.DefaultOrder).ToListAsync();
            }
            if (chain.Count == 0) return SvcResult<SigningRequestDto>.Fail(400, "沒有可用的簽署順序，請先設定組織預設簽署名冊。");

            // Amount limits: every signer in the chain must be able to approve this amount.
            foreach (var s in chain)
                if (s.AmountLimit.HasValue && s.AmountLimit.Value < cbi.amt)
                {
                    var u = await _users.FindByIdAsync(s.UserId);
                    return SvcResult<SigningRequestDto>.Fail(400,
                        $"簽署人 {u?.UserName ?? s.UserId}（{s.RoleLabel}）的簽署額度 {s.AmountLimit:N0} 低於支票金額 {cbi.amt:N0}。");
                }

            // Every signer needs a bound certificate before we start (fail early, not at the 3rd signer).
            var names = new Dictionary<string, string?>();
            foreach (var s in chain)
            {
                var u = await _users.FindByIdAsync(s.UserId);
                if (u == null) return SvcResult<SigningRequestDto>.Fail(400, $"找不到簽署人帳號 {s.UserId}。");
                var tp = await _users.GetAuthenticationTokenAsync(u, "NIAdminV1", "ECheck");
                if (string.IsNullOrEmpty(tp))
                    return SvcResult<SigningRequestDto>.Fail(400, $"簽署人 {u.UserName} 尚未綁定簽章憑證。");
                names[s.UserId] = u.UserName;
            }

            string unsignedBase64 = Base64UrlHelper.Encode(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(input.SignedPayload, _json)));
            var req = new SigningRequest
            {
                OrganizationId = org.Id,
                PayingBkCod = cbi.payingBkCod,
                DrwrAcctNo = cbi.drwrAcctNo,
                InitiatedByUserId = initiator.Id,
                Amount = cbi.amt,
                CheckNo = cbi.checkNo,
                UnsignedPayloadBase64 = unsignedBase64,
                UserUnsignedDataJson = JsonConvert.SerializeObject(input.UserUnsignedData, _json),
                ExpiresAt = input.ExpiresAt ?? DateTimeOffset.UtcNow.AddDays(7),
                StatusDisplay = $"待簽署(0/{chain.Count})",
            };
            for (int i = 0; i < chain.Count; i++)
                req.Steps.Add(new SigningRequestStep
                {
                    Order = i, SignerUserId = chain[i].UserId, SignerUserName = names[chain[i].UserId],
                    RoleLabel = chain[i].RoleLabel, AmountLimitSnapshot = chain[i].AmountLimit,
                });
            req.Events.Add(new SigningRequestEvent { ActorUserId = initiator.Id, Action = "Created" });
            _db.SigningRequests.Add(req);
            await _db.SaveChangesAsync();

            await NotifyTurnAsync(req, org.Name, previousSigner: null);
            return SvcResult<SigningRequestDto>.Success(await ToDtoAsync(req, org.Name, initiator.Id, includeDetail: false));
        }

        // ------------------------------------------------------------------ read
        /// <summary>Requests waiting for this user to sign (onlyMyTurn) or every request they take part in.</summary>
        public async Task<List<SigningRequestDto>> InboxAsync(Custom_IdentityUser user, bool onlyMyTurn = true)
        {
            var q = _db.SigningRequests.Include(r => r.Steps).Include(r => r.Organization)
                .Where(r => r.Steps.Any(s => s.SignerUserId == user.Id) || r.InitiatedByUserId == user.Id);
            if (onlyMyTurn)
                q = q.Where(r => r.Status == SigningRequestStatus.AwaitingSignatures
                    && r.Steps.Any(s => s.Order == r.NextStepIndex && s.SignerUserId == user.Id));
            var list = await q.OrderByDescending(r => r.CreatedAt).Take(200).ToListAsync();
            var res = new List<SigningRequestDto>();
            foreach (var r in list) res.Add(await ToDtoAsync(r, r.Organization.Name, user.Id, includeDetail: false));
            return res;
        }

        public async Task<SvcResult<SigningRequestDto>> GetDetailAsync(Custom_IdentityUser user, Guid id)
        {
            var r = await LoadAsync(id);
            if (r == null) return SvcResult<SigningRequestDto>.Fail(404, "找不到簽署申請。");
            if (!await CanSeeAsync(r, user)) return SvcResult<SigningRequestDto>.Fail(403, "您不在此簽署流程中。");
            return SvcResult<SigningRequestDto>.Success(await ToDtoAsync(r, r.Organization.Name, user.Id, includeDetail: true));
        }

        /// <summary>組織管理帳號（Organizations.OrgUserId）查詢本組織所有簽署申請的歷史紀錄 - 與
        /// InboxAsync 不同，不限於目前使用者本人參與/發起的申請，而是整個組織的全部紀錄，供「簽署紀錄
        /// 查詢」頁面搜尋與檢視。僅回傳列表層級資料（Steps，不含 Events/PayloadJson/ToBeSign）；要看
        /// 某一筆的完整時間軸（SigningRequestEvent）與內容，仍是點進去呼叫既有的 GetDetailAsync（org-admin
        /// 已經在 CanSeeAsync 的允許範圍內，見該方法的 r.Organization.OrgUserId == u.Id 判斷）。</summary>
        public async Task<SvcResult<List<SigningRequestDto>>> SearchAsync(
            Custom_IdentityUser user, long organizationId, SigningRequestSearchFilter filter)
        {
            var org = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == organizationId && o.IsActive);
            if (org == null) return SvcResult<List<SigningRequestDto>>.Fail(404, "找不到組織。");
            if (org.OrgUserId != user.Id) return SvcResult<List<SigningRequestDto>>.Fail(403, "只有組織管理帳號可以查詢簽署紀錄。");

            var q = _db.SigningRequests.Include(r => r.Steps).Where(r => r.OrganizationId == organizationId);
            if (filter.Status.HasValue) q = q.Where(r => r.Status == filter.Status.Value);
            if (!string.IsNullOrWhiteSpace(filter.CheckNo)) q = q.Where(r => r.CheckNo != null && r.CheckNo.Contains(filter.CheckNo.Trim()));
            if (!string.IsNullOrWhiteSpace(filter.SignerUserName))
                q = q.Where(r => r.Steps.Any(s => s.SignerUserName != null && s.SignerUserName.Contains(filter.SignerUserName.Trim())));
            if (filter.CreatedFrom.HasValue) q = q.Where(r => r.CreatedAt >= filter.CreatedFrom.Value);
            if (filter.CreatedTo.HasValue) q = q.Where(r => r.CreatedAt <= filter.CreatedTo.Value);

            var list = await q.OrderByDescending(r => r.CreatedAt).Take(500).ToListAsync();
            var res = new List<SigningRequestDto>();
            foreach (var r in list) res.Add(await ToDtoAsync(r, org.Name, user.Id, includeDetail: false));
            return SvcResult<List<SigningRequestDto>>.Success(res);
        }

        /// <summary>單筆簽署申請的「稽核包」(ZIP)：人類可讀摘要 + metadata.json + 原始簽署資料
        /// (unsigned_payload.bin / signed.p7m)，供日後需要向銀行/稽核/法律單位佐證「誰在何時以何
        /// 順序簽署」時直接匯出使用 - 跟 SearchAsync 一樣，只有組織管理帳號可以匯出。
        /// <summary>Writes one SigningRequest's audit-packet entries (summary.txt, metadata.json,
        /// unsigned_payload.bin, signed.p7m) into an already-open ZipArchive, with each entry name
        /// prefixed by `prefix` - "" for a single-request export (entries at the zip root), or a
        /// "<folder>/" prefix for the bulk export so each request gets its own subfolder. r.Steps/
        /// r.Events must already be loaded (Include'd).</summary>
        private static void WriteAuditPacketEntries(ZipArchive zip, SigningRequest r, string prefix)
        {
            var steps = r.Steps.OrderBy(s => s.Order).ToList();
            var events = r.Events.OrderBy(e => e.At).ToList();

            var sb = new StringBuilder();
            sb.AppendLine("支票簽署稽核包 / Signing Audit Packet");
            sb.AppendLine($"匯出時間 (UTC): {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine($"組織: {r.Organization.Name} ({r.Organization.OrgCode})");
            sb.AppendLine($"支票號碼: {r.CheckNo}");
            sb.AppendLine($"付款行: {r.PayingBkCod}  帳號: {r.DrwrAcctNo}");
            sb.AppendLine($"金額: {r.Amount:N0}");
            sb.AppendLine($"發起人 (UserId): {r.InitiatedByUserId}");
            sb.AppendLine($"建立於: {r.CreatedAt:yyyy-MM-dd HH:mm:ss}  逾期: {r.ExpiresAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"狀態: {r.Status} ({r.StatusDisplay})");
            if (r.CompletedAt.HasValue) sb.AppendLine($"完成於: {r.CompletedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("== 簽署順序與進度 ==");
            foreach (var s in steps)
            {
                sb.AppendLine($"[{s.Order + 1}] {s.SignerUserName} ({s.RoleLabel})  額度:{(s.AmountLimitSnapshot.HasValue ? s.AmountLimitSnapshot.Value.ToString("N0") : "不限")}  " +
                    $"狀態:{s.Status}  時間:{(s.ActedAt.HasValue ? s.ActedAt.Value.ToString("yyyy-MM-dd HH:mm:ss") : "-")}  憑證指紋:{s.CertThumbprint}  簽章雜湊:{s.SignatureHashHex}");
                if (!string.IsNullOrEmpty(s.DeclineReason)) sb.AppendLine($"    拒絕原因: {s.DeclineReason}");
            }
            sb.AppendLine();
            sb.AppendLine("== 事件時間軸 ==");
            foreach (var e in events)
                sb.AppendLine($"{e.At:yyyy-MM-dd HH:mm:ss}  {e.Action}  {e.ActorUserId}  {e.Detail}");
            if (!string.IsNullOrEmpty(r.SubmitResult))
            {
                sb.AppendLine();
                sb.AppendLine("== 送出銀行結果 ==");
                sb.AppendLine(r.SubmitResult);
            }

            var metadata = new
            {
                r.Id, r.CheckNo, r.PayingBkCod, r.DrwrAcctNo, r.Amount, r.InitiatedByUserId,
                r.CreatedAt, r.ExpiresAt, r.CompletedAt, Status = r.Status.ToString(), r.StatusDisplay,
                Organization = new { r.Organization.Id, r.Organization.OrgCode, r.Organization.Name },
                Steps = steps.Select(s => new
                {
                    s.Order, s.SignerUserId, s.SignerUserName, s.RoleLabel, s.AmountLimitSnapshot,
                    Status = s.Status.ToString(), s.ActedAt, s.CertThumbprint, s.SignatureHashHex, s.DeclineReason,
                }),
                Events = events.Select(e => new { e.At, e.ActorUserId, e.Action, e.Detail }),
                r.SubmitResult,
            };
            var metadataJson = System.Text.Json.JsonSerializer.Serialize(metadata, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });

            void WriteEntry(string name, byte[] bytes)
            {
                var entry = zip.CreateEntry(prefix + name, CompressionLevel.Optimal);
                using var es = entry.Open();
                es.Write(bytes, 0, bytes.Length);
            }
            WriteEntry("summary.txt", Encoding.UTF8.GetBytes(sb.ToString()));
            WriteEntry("metadata.json", Encoding.UTF8.GetBytes(metadataJson));
            if (!string.IsNullOrEmpty(r.UnsignedPayloadBase64))
            {
                try { WriteEntry("unsigned_payload.bin", Convert.FromBase64String(r.UnsignedPayloadBase64)); }
                catch (FormatException) { /* not valid base64 - skip rather than fail the whole export */ }
            }
            if (!string.IsNullOrEmpty(r.PartialSignedCmsBase64))
            {
                try { WriteEntry("signed.p7m", Convert.FromBase64String(r.PartialSignedCmsBase64)); }
                catch (FormatException) { /* not valid base64 - skip rather than fail the whole export */ }
            }
        }

        public async Task<SvcResult<AuditPacketResult>> ExportAuditPacketAsync(Custom_IdentityUser user, Guid requestId)
        {
            var r = await _db.SigningRequests.Include(x => x.Organization).Include(x => x.Steps).Include(x => x.Events)
                .FirstOrDefaultAsync(x => x.Id == requestId);
            if (r == null) return SvcResult<AuditPacketResult>.Fail(404, "找不到簽署申請。");
            if (r.Organization == null || r.Organization.OrgUserId != user.Id)
                return SvcResult<AuditPacketResult>.Fail(403, "只有組織管理帳號可以匯出稽核包。");

            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                WriteAuditPacketEntries(zip, r, prefix: "");

            var safeCheckNo = string.IsNullOrWhiteSpace(r.CheckNo) ? r.Id.ToString() : r.CheckNo.Trim();
            var fileName = $"audit_{safeCheckNo}_{DateTime.UtcNow:yyyyMMddHHmmss}.zip";
            return SvcResult<AuditPacketResult>.Success(new AuditPacketResult { ZipBytes = ms.ToArray(), FileName = fileName });
        }

        /// <summary>Same as ExportAuditPacketAsync but for every request matching the current
        /// 簽署紀錄查詢 filter (identical filter semantics and 500-row cap to SearchAsync) - one
        /// combined ZIP, each request's four files under its own "<CheckNo-or-noCheckNo>_<Id>/"
        /// subfolder (the Id suffix keeps folder names unique even when CheckNo repeats or is
        /// blank). Only the organization's admin account may call this.</summary>
        public async Task<SvcResult<AuditPacketResult>> ExportAuditPacketsBulkAsync(
            Custom_IdentityUser user, long organizationId, SigningRequestSearchFilter filter)
        {
            var org = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == organizationId && o.IsActive);
            if (org == null) return SvcResult<AuditPacketResult>.Fail(404, "找不到組織。");
            if (org.OrgUserId != user.Id) return SvcResult<AuditPacketResult>.Fail(403, "只有組織管理帳號可以匯出稽核包。");

            var q = _db.SigningRequests.Include(r => r.Organization).Include(r => r.Steps).Include(r => r.Events)
                .Where(r => r.OrganizationId == organizationId);
            if (filter.Status.HasValue) q = q.Where(r => r.Status == filter.Status.Value);
            if (!string.IsNullOrWhiteSpace(filter.CheckNo)) q = q.Where(r => r.CheckNo != null && r.CheckNo.Contains(filter.CheckNo.Trim()));
            if (!string.IsNullOrWhiteSpace(filter.SignerUserName))
                q = q.Where(r => r.Steps.Any(s => s.SignerUserName != null && s.SignerUserName.Contains(filter.SignerUserName.Trim())));
            if (filter.CreatedFrom.HasValue) q = q.Where(r => r.CreatedAt >= filter.CreatedFrom.Value);
            if (filter.CreatedTo.HasValue) q = q.Where(r => r.CreatedAt <= filter.CreatedTo.Value);

            var list = await q.OrderByDescending(r => r.CreatedAt).Take(500).ToListAsync();
            if (list.Count == 0) return SvcResult<AuditPacketResult>.Fail(404, "沒有符合條件的紀錄可匯出。");

            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                foreach (var r in list)
                {
                    var safeCheckNo = string.IsNullOrWhiteSpace(r.CheckNo) ? "noCheckNo" : r.CheckNo.Trim();
                    WriteAuditPacketEntries(zip, r, $"{safeCheckNo}_{r.Id}/");
                }
            }

            var fileName = $"audit_bulk_{org.OrgCode}_{DateTime.UtcNow:yyyyMMddHHmmss}.zip";
            return SvcResult<AuditPacketResult>.Success(new AuditPacketResult { ZipBytes = ms.ToArray(), FileName = fileName });
        }

        // ------------------------------------------------------------------ sign
        /// <param name="stepUpCheck">Runs the Passkey step-up check against the exact text signed (see SigningStepUp).</param>
        public async Task<SvcResult<SigningRequestDto>> SignAsync(
            Custom_IdentityUser user, Guid id, Guid? intentId)
        {
            var r = await LoadAsync(id);
            if (r == null) return SvcResult<SigningRequestDto>.Fail(404, "找不到簽署申請。");
            if (r.Status != SigningRequestStatus.AwaitingSignatures)
                return SvcResult<SigningRequestDto>.Fail(400, $"此申請目前狀態為 {r.Status}，不能簽署。");
            if (r.ExpiresAt < DateTimeOffset.UtcNow)
            {
                await ExpireAsync(r);
                return SvcResult<SigningRequestDto>.Fail(400, "此簽署申請已逾期。");
            }

            var step = r.Steps.FirstOrDefault(s => s.Order == r.NextStepIndex);
            if (step == null) return SvcResult<SigningRequestDto>.Fail(500, "資料不一致：找不到下一位簽署人。");
            if (step.SignerUserId != user.Id)
                return SvcResult<SigningRequestDto>.Fail(403, "目前尚未輪到您簽署。");

            // Live membership + limit re-check (roster or limits may have changed since creation).
            var member = await _db.OrganizationSigners.FirstOrDefaultAsync(s =>
                s.OrganizationId == r.OrganizationId && s.UserId == user.Id && s.IsActive);
            if (member == null) return SvcResult<SigningRequestDto>.Fail(403, "您已不是此組織的有效簽署成員。");
            if (member.AmountLimit.HasValue && member.AmountLimit.Value < r.Amount)
                return SvcResult<SigningRequestDto>.Fail(403, $"您的簽署額度 {member.AmountLimit:N0} 低於支票金額 {r.Amount:N0}。");

            string? thumb = await _users.GetAuthenticationTokenAsync(user, "NIAdminV1", "ECheck");
            if (string.IsNullOrEmpty(thumb)) return SvcResult<SigningRequestDto>.Fail(400, "您尚未綁定簽章憑證。");

            var (allowed, stepErr) = await EnforceStepUpAsync(user, intentId, r.UnsignedPayloadBase64);
            if (!allowed) return SvcResult<SigningRequestDto>.Fail(400, stepErr!);

            // Chain link: previous step's recorded signature hash (genesis for step 0).
            byte[]? prevHash = null;
            if (step.Order > 0)
            {
                var prev = r.Steps.First(s => s.Order == step.Order - 1);
                if (string.IsNullOrEmpty(prev.SignatureHashHex))
                    return SvcResult<SigningRequestDto>.Fail(500, "資料不一致：上一位簽署人缺少簽章雜湊。");
                prevHash = Convert.FromHexString(prev.SignatureHashHex);
            }

            string solo;
            try
            {
                solo = await Task.Run(() => ChainedPkcs7Signer.SignChainedFromStore(
                    r.UnsignedPayloadBase64, thumb, step.Order, prevHash));
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Chained signing failed for {User} on {Req}", user.UserName, r.Id);
                return SvcResult<SigningRequestDto>.Fail(500, "簽章失敗: " + ex.Message);
            }

            string merged;
            try
            {
                var blobs = new List<string>();
                if (!string.IsNullOrEmpty(r.PartialSignedCmsBase64)) blobs.Add(r.PartialSignedCmsBase64);
                blobs.Add(solo);
                merged = blobs.Count == 1 ? solo : BouncyCastlePkcs7Signer.MergeSignedData(blobs);
            }
            catch (Exception ex) { return SvcResult<SigningRequestDto>.Fail(500, "合併簽章失敗: " + ex.Message); }

            // Verify the whole chain so far before we persist anything.
            if (!ChainedPkcs7Signer.TryVerifyChain(merged, Encoding.UTF8.GetBytes(r.UnsignedPayloadBase64),
                    step.Order + 1, out string chainErr, out var hashes))
                return SvcResult<SigningRequestDto>.Fail(500, "簽章鏈驗證失敗: " + chainErr);

            r.PartialSignedCmsBase64 = merged;
            step.Status = SigningStepStatus.Signed;
            step.ActedAt = DateTimeOffset.UtcNow;
            step.CertThumbprint = thumb;
            step.SignatureHashHex = Convert.ToHexString(hashes[step.Order]);
            r.NextStepIndex++;
            r.Events.Add(new SigningRequestEvent { ActorUserId = user.Id, Action = "Signed", Detail = $"step {step.Order}" });

            bool last = r.NextStepIndex >= r.Steps.Count;
            r.StatusDisplay = $"待簽署({r.NextStepIndex}/{r.Steps.Count})";
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException)
            {
                return SvcResult<SigningRequestDto>.Fail(409, "此申請已被其他請求同時異動，請重新整理後再試。");
            }

            if (last) await FinalizeAsync(r, user.UserName);
            else await NotifyTurnAsync(r, r.Organization.Name, previousSigner: user);

            return SvcResult<SigningRequestDto>.Success(await ToDtoAsync(r, r.Organization.Name, user.Id, includeDetail: false));
        }

        // ------------------------------------------------------------------ decline / cancel / resubmit
        public async Task<SvcResult<SigningRequestDto>> DeclineAsync(Custom_IdentityUser user, Guid id, string? reason)
        {
            var r = await LoadAsync(id);
            if (r == null) return SvcResult<SigningRequestDto>.Fail(404, "找不到簽署申請。");
            if (r.Status != SigningRequestStatus.AwaitingSignatures)
                return SvcResult<SigningRequestDto>.Fail(400, $"此申請目前狀態為 {r.Status}。");
            var step = r.Steps.FirstOrDefault(s => s.Order == r.NextStepIndex);
            if (step == null || step.SignerUserId != user.Id)
                return SvcResult<SigningRequestDto>.Fail(403, "目前尚未輪到您。");

            step.Status = SigningStepStatus.Declined;
            step.ActedAt = DateTimeOffset.UtcNow;
            step.DeclineReason = reason?.Length > 300 ? reason[..300] : reason;
            r.Status = SigningRequestStatus.Rejected;
            r.StatusDisplay = "已拒絕";
            r.Events.Add(new SigningRequestEvent { ActorUserId = user.Id, Action = "Declined", Detail = step.DeclineReason });
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return SvcResult<SigningRequestDto>.Fail(409, "此申請已被同時異動，請重新整理。"); }

            await NotifyOutcomeAsync(r, "Rejected", $"{user.UserName} 拒絕簽署支票 {r.CheckNo}", step.DeclineReason);
            return SvcResult<SigningRequestDto>.Success(await ToDtoAsync(r, r.Organization.Name, user.Id, false));
        }

        /// <summary>Initiator or an organization admin (the org's own account) may cancel while awaiting signatures.</summary>
        public async Task<SvcResult<SigningRequestDto>> CancelAsync(Custom_IdentityUser user, Guid id)
        {
            var r = await LoadAsync(id);
            if (r == null) return SvcResult<SigningRequestDto>.Fail(404, "找不到簽署申請。");
            if (r.Status != SigningRequestStatus.AwaitingSignatures)
                return SvcResult<SigningRequestDto>.Fail(400, $"此申請目前狀態為 {r.Status}。");
            if (user.Id != r.InitiatedByUserId && user.Id != r.Organization.OrgUserId)
                return SvcResult<SigningRequestDto>.Fail(403, "只有發起人或組織管理帳號可以取消。");

            r.Status = SigningRequestStatus.Cancelled;
            r.StatusDisplay = "已取消";
            r.Events.Add(new SigningRequestEvent { ActorUserId = user.Id, Action = "Cancelled" });
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return SvcResult<SigningRequestDto>.Fail(409, "此申請已被同時異動，請重新整理。"); }
            await NotifyOutcomeAsync(r, "Cancelled", $"支票 {r.CheckNo} 的簽署申請已被取消", null);
            return SvcResult<SigningRequestDto>.Success(await ToDtoAsync(r, r.Organization.Name, user.Id, false));
        }

        /// <summary>Retries the hand-off to the bank for a request whose signatures are complete but SendCheck failed.</summary>
        public async Task<SvcResult<SigningRequestDto>> ResubmitAsync(Custom_IdentityUser user, Guid id)
        {
            var r = await LoadAsync(id);
            if (r == null) return SvcResult<SigningRequestDto>.Fail(404, "找不到簽署申請。");
            if (r.Status != SigningRequestStatus.SubmitFailed)
                return SvcResult<SigningRequestDto>.Fail(400, "只有『送出失敗』的申請可以重送。");
            if (user.Id != r.InitiatedByUserId && user.Id != r.Organization.OrgUserId)
                return SvcResult<SigningRequestDto>.Fail(403, "只有發起人或組織管理帳號可以重送。");
            r.Events.Add(new SigningRequestEvent { ActorUserId = user.Id, Action = "Resubmitted" });
            await FinalizeAsync(r, user.UserName);
            return SvcResult<SigningRequestDto>.Success(await ToDtoAsync(r, r.Organization.Name, user.Id, false));
        }

        /// <summary>Called by a background job: flips overdue requests to Expired and notifies.</summary>
        public async Task<int> SweepExpiredAsync()
        {
            var due = await _db.SigningRequests.Include(r => r.Steps).Include(r => r.Organization)
                .Where(r => r.Status == SigningRequestStatus.AwaitingSignatures && r.ExpiresAt < DateTimeOffset.UtcNow)
                .ToListAsync();
            foreach (var r in due) await ExpireAsync(r);
            return due.Count;
        }

        // ------------------------------------------------------------------ internals
        private async Task<SigningRequest?> LoadAsync(Guid id) =>
            await _db.SigningRequests.Include(r => r.Steps).Include(r => r.Events).Include(r => r.Organization)
                .FirstOrDefaultAsync(r => r.Id == id);

        private async Task<bool> CanSeeAsync(SigningRequest r, Custom_IdentityUser u) =>
            r.InitiatedByUserId == u.Id || r.Organization.OrgUserId == u.Id || r.Steps.Any(s => s.SignerUserId == u.Id);

        private async Task ExpireAsync(SigningRequest r)
        {
            r.Status = SigningRequestStatus.Expired;
            r.StatusDisplay = "已逾期";
            r.Events.Add(new SigningRequestEvent { Action = "Expired" });
            try { await _db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return; }
            await NotifyOutcomeAsync(r, "Expired", $"支票 {r.CheckNo} 的簽署申請已逾期", null);
        }

        private async Task FinalizeAsync(SigningRequest r, string? actorUserName)
        {
            // Last chance integrity check on the complete chain before the bank sees it.
            if (!ChainedPkcs7Signer.TryVerifyChain(r.PartialSignedCmsBase64!, Encoding.UTF8.GetBytes(r.UnsignedPayloadBase64),
                    r.Steps.Count, out string err, out _))
            {
                await MarkSubmitFailedAsync(r, "最終簽章鏈驗證失敗: " + err);
                return;
            }

            var transData = new Map.TransData<UserUnsignedData>
            {
                userUnsignedData = JsonConvert.DeserializeObject<UserUnsignedData>(r.UserUnsignedDataJson!, _json),
                userSignedSignature = r.PartialSignedCmsBase64,
            };

            // BUGFIX: this used to forward `bearer` - the JWT the SIGNER who completed the chain
            // happened to authenticate to NIAdminV1 with - straight through as the Authorization
            // header on this NIAdminV1-to-NIBankECheck service call. That conflates a human user's
            // own NIAdminV1 session token with the credential this microservice-to-microservice
            // hand-off actually needs, and NIBankECheck's own JWT validation rejects it outright
            // whenever NIAdminV1's and NIBankECheck's configured JWT:ValidIssuer values differ (as
            // they currently do) - surfacing as 401 TOKEN_INVALID regardless of which signer
            // completes the chain. Read NIBankECheck's own access token the same way
            // ApiTestClientBlazor's NIBankECheckQueryService.EnsureTokenAsync already does: from
            // NIAdminV1's own NIDictionary (volumn "NIBankECheckIP", field "Token") - the one shared
            // place a prior NIBankECheck login's token pair is actually persisted - via
            // _dictionaryService directly, since this code already runs inside NIAdminV1 (no need
            // for the HTTP round-trip the Blazor client uses). The login user's own JWT (formerly
            // threaded through here as `bearer`/`bearerForBank` from SignAsync/ResubmitAsync/the
            // controller's HttpContext.GetTokenAsync) has been removed end-to-end, since it's never
            // used for this call anymore.
            string? bearerForBank = await _dictionaryService.HGET(BankECheckDictVolumn, "Token");
            if (string.IsNullOrEmpty(bearerForBank))
            {
                await MarkSubmitFailedAsync(r, "NIDictionary 中尚無已儲存的 NIBankECheck 權杖，請先透過其他方式登入 NIBankECheck 並完成一次登入（將權杖存入 NIDictionary）。");
                return;
            }

            try
            {
                var client = _http.CreateClient("BankECheck");
                using var msg = new HttpRequestMessage(HttpMethod.Post, "api/OutGoing/SendCheck?flagType=false")
                {
                    Content = new StringContent(JsonConvert.SerializeObject(transData), Encoding.UTF8, "application/json")
                };
                msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerForBank);
                // Tag this call with the human signer/resubmitter who triggered it, the same
                // convention ApiTestClientBlazor's NIBankECheckQueryService.EnsureTokenAsync already
                // follows - NIBankECheck's ActionFilter.OnActionExecuting reads this header (if
                // present) and logs it into ControllerTrace.Req_ParamList so the audit trail still
                // records which person drove the SendCheck call, even though the Bearer token itself
                // is now the shared NIBankECheck credential from NIDictionary rather than that
                // person's own token.
                if (!string.IsNullOrWhiteSpace(actorUserName)) msg.Headers.Add("actor", actorUserName);
                using var resp = await client.SendAsync(msg);
                string body = await resp.Content.ReadAsStringAsync();
                r.SubmitResult = body.Length > 8000 ? body[..8000] : body;
                if (resp.IsSuccessStatusCode)
                {
                    r.Status = SigningRequestStatus.Complete;
                    r.StatusDisplay = "已簽發";
                    r.CompletedAt = DateTimeOffset.UtcNow;
                    r.Events.Add(new SigningRequestEvent { Action = "Completed" });
                    await _db.SaveChangesAsync();
                    await NotifyOutcomeAsync(r, "Completed", $"支票 {r.CheckNo} 已完成簽署並送出", null);
                }
                else await MarkSubmitFailedAsync(r, $"銀行回應 {(int)resp.StatusCode}: {r.SubmitResult}");
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "SendCheck hand-off failed for {Req}", r.Id);
                await MarkSubmitFailedAsync(r, ex.Message);
            }
        }

        private async Task MarkSubmitFailedAsync(SigningRequest r, string detail)
        {
            r.Status = SigningRequestStatus.SubmitFailed;
            r.StatusDisplay = "送出失敗";
            r.SubmitResult = detail.Length > 8000 ? detail[..8000] : detail;
            r.Events.Add(new SigningRequestEvent { Action = "SubmitFailed", Detail = detail.Length > 300 ? detail[..300] : detail });
            await _db.SaveChangesAsync();
            await NotifyOutcomeAsync(r, "Rejected", $"支票 {r.CheckNo} 全部簽署完成，但送出失敗", detail.Length > 300 ? detail[..300] : detail);
        }

        private async Task NotifyTurnAsync(SigningRequest r, string orgName, Custom_IdentityUser? previousSigner)
        {
            var next = r.Steps.FirstOrDefault(s => s.Order == r.NextStepIndex);
            if (next == null) return;
            string who = previousSigner?.UserName ?? "發起人";
            await _notifier.NotifyAsync(new UserNotification
            {
                UserId = next.SignerUserId,
                Type = previousSigner == null ? "SignRequested" : "SignedByPrevious",
                Title = $"待您簽署：{orgName} 支票 {r.CheckNo}，金額 {r.Amount:N0}",
                Body = $"{who} 已完成上一步，輪到您（{next.RoleLabel}）簽署。逾期時間 {r.ExpiresAt:yyyy-MM-dd HH:mm}。",
                SigningRequestId = r.Id,
            });
            r.Events.Add(new SigningRequestEvent { Action = "Notified", Detail = next.SignerUserName });
            await _db.SaveChangesAsync();
        }

        private async Task NotifyOutcomeAsync(SigningRequest r, string type, string title, string? body)
        {
            var targets = r.Steps.Select(s => s.SignerUserId).Append(r.InitiatedByUserId).Distinct();
            foreach (var uid in targets)
                await _notifier.NotifyAsync(new UserNotification { UserId = uid, Type = type, Title = title, Body = body, SigningRequestId = r.Id });
        }

        /// <summary>Same rules as AccountController.EnforceStepUpIfEnrolledAsync, applied to this request's payload text.</summary>
        private async Task<(bool Allowed, string? Error)> EnforceStepUpAsync(Custom_IdentityUser user, Guid? intentId, string toBeSign)
        {
            if (!await _db.WebAuthnCredentials.AnyAsync(c => c.UserId == user.Id)) return (true, null);
            if (intentId == null) return (false, "此帳號已註冊 Passkey，簽章前必須先完成身分驗證（缺少 IntentId）。");
            var intent = await _db.SigningIntents.FirstOrDefaultAsync(i => i.IntentId == intentId.Value);
            if (intent == null || intent.UserId != user.Id) return (false, "找不到對應的簽章驗證請求。");
            if (intent.Status != SigningIntentStatus.Verified) return (false, "簽章驗證尚未完成或已被使用，請重新驗證。");
            if (intent.ExpiresAt < DateTimeOffset.UtcNow)
            {
                intent.Status = SigningIntentStatus.Expired; await _db.SaveChangesAsync();
                return (false, "簽章驗證已逾期，請重新驗證。");
            }
            if (!SHA256.HashData(Encoding.UTF8.GetBytes(toBeSign)).AsSpan().SequenceEqual(intent.DocumentHash))
                return (false, "待簽內容與驗證時核對的內容不一致，請重新驗證。");
            intent.Status = SigningIntentStatus.Consumed;
            await _db.SaveChangesAsync();
            return (true, null);
        }

        private async Task<SigningRequestDto> ToDtoAsync(SigningRequest r, string orgName, string viewerId, bool includeDetail)
        {
            bool myTurn = r.Status == SigningRequestStatus.AwaitingSignatures &&
                          r.Steps.Any(s => s.Order == r.NextStepIndex && s.SignerUserId == viewerId);
            var dto = new SigningRequestDto
            {
                Id = r.Id, OrganizationId = r.OrganizationId, OrganizationName = orgName,
                PayingBkCod = r.PayingBkCod, DrwrAcctNo = r.DrwrAcctNo, CheckNo = r.CheckNo, Amount = r.Amount,
                Status = r.Status.ToString(), StatusDisplay = r.StatusDisplay, NextStepIndex = r.NextStepIndex,
                IsMyTurn = myTurn, InitiatedByUserId = r.InitiatedByUserId, CreatedAt = r.CreatedAt, ExpiresAt = r.ExpiresAt,
                Steps = r.Steps.OrderBy(s => s.Order).Select(s => new SigningStepDto
                {
                    Order = s.Order, SignerUserId = s.SignerUserId, SignerUserName = s.SignerUserName, RoleLabel = s.RoleLabel,
                    AmountLimit = s.AmountLimitSnapshot, Status = s.Status.ToString(), ActedAt = s.ActedAt, DeclineReason = s.DeclineReason,
                }).ToList(),
            };
            if (includeDetail)
            {
                dto.PayloadJson = Encoding.UTF8.GetString(Base64UrlHelper.Decode(r.UnsignedPayloadBase64));
                if (myTurn) dto.ToBeSign = r.UnsignedPayloadBase64;
                if (r.Status == SigningRequestStatus.SubmitFailed) dto.SubmitResult = r.SubmitResult;
                dto.Events = r.Events.OrderBy(e => e.At).Select(e => new SigningEventDto
                {
                    At = e.At, ActorUserId = e.ActorUserId, Action = e.Action, Detail = e.Detail,
                }).ToList();
            }
            await Task.CompletedTask;
            return dto;
        }
    }
}
