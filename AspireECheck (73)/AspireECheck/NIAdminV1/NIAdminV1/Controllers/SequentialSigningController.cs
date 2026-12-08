using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;

namespace NIAdminV1.Controllers
{
    public class SignRequestBody { public Guid? IntentId { get; set; } }
    public class DeclineRequestBody { public string? Reason { get; set; } }

    /// <summary>
    /// Sequential signing for organization check accounts: initiate, inbox, detail, sign, decline,
    /// cancel, resubmit. The caller is ALWAYS taken from the JWT - never from the request body.
    /// </summary>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    //[Authorize]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SequentialSigningController : ControllerBase
    {
        private readonly SequentialSigningService _svc;
        private readonly UserManager<Custom_IdentityUser> _users;
        private readonly Identity_DbContext _db;

        public SequentialSigningController(SequentialSigningService svc, UserManager<Custom_IdentityUser> users, Identity_DbContext db)
        { _svc = svc; _users = users; _db = db; }

        private async Task<Custom_IdentityUser?> Me() =>
            string.IsNullOrEmpty(User?.Identity?.Name) ? null : await _users.FindByNameAsync(User.Identity!.Name!);

        private ActionResult Map<T>(SvcResult<T> r) => r.Ok ? Ok(r.Value) : StatusCode(r.Status, r.Error);

        /// <summary>Organizations the caller can sign for, with the caller's limit and accounts.</summary>
        [HttpGet]
        public async Task<ActionResult> MyOrganizations(CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            var rows = await _db.OrganizationSigners.Where(s => s.UserId == me.Id && s.IsActive)
                .Select(s => new
                {
                    s.OrganizationId, s.Organization.OrgCode, s.Organization.Name, s.RoleLabel, s.AmountLimit, s.CanInitiate,
                    Accounts = s.Organization.Accounts.Where(a => a.IsActive).Select(a => new { a.PayingBkCod, a.DrwrAcctNo }).ToList(),
                }).ToListAsync(ct);
            return Ok(rows);
        }

        /// <summary>Default signing order of an organization (members only).</summary>
        [HttpGet]
        public async Task<ActionResult> OrganizationRoster(long organizationId, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            bool member = await _db.OrganizationSigners.AnyAsync(s => s.OrganizationId == organizationId && s.UserId == me.Id && s.IsActive, ct)
                          || await _db.Organizations.AnyAsync(o => o.Id == organizationId && o.OrgUserId == me.Id, ct);
            if (!member) return Forbid();
            var rows = await (from s in _db.OrganizationSigners
                              join u in _db.Users on s.UserId equals u.Id
                              where s.OrganizationId == organizationId && s.IsActive
                              orderby s.DefaultOrder == null, s.DefaultOrder
                              select new { s.UserId, u.UserName, s.RoleLabel, s.AmountLimit, s.CanInitiate, s.DefaultOrder }).ToListAsync(ct);
            return Ok(rows);
        }

        [HttpPost]
        public async Task<ActionResult> Create([FromBody] CreateSigningRequestInput input, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Map(await _svc.CreateAsync(me, input));
        }

        /// <summary>Requests waiting for the caller (onlyMyTurn=true) or all they take part in.</summary>
        [HttpGet]
        public async Task<ActionResult> Inbox(bool onlyMyTurn = true, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Ok(await _svc.InboxAsync(me, onlyMyTurn));
        }

        /// <summary>組織管理帳號查詢本組織全部簽署申請的歷史紀錄（「簽署紀錄查詢」頁面）- 所有篩選條件皆為
        /// 可選。只有該組織的管理帳號（Organizations.OrgUserId）可以呼叫，否則回傳 403。</summary>
        [HttpGet]
        public async Task<ActionResult> Search(long organizationId, SigningRequestStatus? status = null,
            string? checkNo = null, string? signerUserName = null, DateTimeOffset? createdFrom = null, DateTimeOffset? createdTo = null, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            var filter = new SigningRequestSearchFilter
            {
                Status = status, CheckNo = checkNo, SignerUserName = signerUserName, CreatedFrom = createdFrom, CreatedTo = createdTo,
            };
            return Map(await _svc.SearchAsync(me, organizationId, filter));
        }

        /// <summary>單筆簽署申請的「稽核包」(ZIP)：人類可讀摘要 + metadata.json + 原始簽署資料
        /// (unsigned_payload.bin / signed.p7m)，可直接交給銀行/稽核/法律單位作為「誰在何時以何
        /// 順序簽署」的佐證。只有組織管理帳號可以匯出，否則回傳 403。</summary>
        [HttpGet]
        public async Task<IActionResult> ExportAuditPacket(Guid id, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            var res = await _svc.ExportAuditPacketAsync(me, id);
            if (!res.Ok) return StatusCode(res.Status, res.Error);
            return File(res.Value!.ZipBytes, "application/zip", res.Value.FileName);
        }

        /// <summary>同 ExportAuditPacket，但一次匯出目前「簽署紀錄查詢」篩選條件下符合的全部紀錄，
        /// 合併成一個 ZIP（每筆各自一個子資料夾）。篩選條件語意與 Search 完全相同。只有組織管理帳號
        /// 可以匯出，否則回傳 403。</summary>
        [HttpGet]
        public async Task<IActionResult> ExportAuditPacketsBulk(long organizationId, SigningRequestStatus? status = null,
            string? checkNo = null, string? signerUserName = null, DateTimeOffset? createdFrom = null, DateTimeOffset? createdTo = null, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            var filter = new SigningRequestSearchFilter
            {
                Status = status, CheckNo = checkNo, SignerUserName = signerUserName, CreatedFrom = createdFrom, CreatedTo = createdTo,
            };
            var res = await _svc.ExportAuditPacketsBulkAsync(me, organizationId, filter);
            if (!res.Ok) return StatusCode(res.Status, res.Error);
            return File(res.Value!.ZipBytes, "application/zip", res.Value.FileName);
        }

        [HttpGet]
        public async Task<ActionResult> Detail(Guid id, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Map(await _svc.GetDetailAsync(me, id));
        }

        /// <summary>Signs the caller's step with their bound certificate. Body.IntentId = verified Passkey SigningIntent
        /// created over Detail.ToBeSign (mandatory when the caller has a Passkey).</summary>
        [HttpPost]
        public async Task<ActionResult> Sign(Guid id, [FromBody] SignRequestBody body, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Map(await _svc.SignAsync(me, id, body?.IntentId));
        }

        [HttpPost]
        public async Task<ActionResult> Decline(Guid id, [FromBody] DeclineRequestBody body, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Map(await _svc.DeclineAsync(me, id, body?.Reason));
        }

        [HttpPost]
        public async Task<ActionResult> Cancel(Guid id, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Map(await _svc.CancelAsync(me, id));
        }

        [HttpPost]
        public async Task<ActionResult> Resubmit(Guid id, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Map(await _svc.ResubmitAsync(me, id));
        }
    }
}
