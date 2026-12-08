using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using System.ComponentModel.DataAnnotations;

namespace NIAdminV1.Controllers
{
    public class CreateOrganizationRequest
    {
        [Required, StringLength(20)] public string OrgCode { get; set; } = null!;
        [Required, StringLength(100)] public string Name { get; set; } = null!;
        /// <summary>UserName of the organization's own account (it administers the roster).</summary>
        [Required] public string OrgUserName { get; set; } = null!;
    }
    public class AddOrgAccountRequest
    {
        public long OrganizationId { get; set; }
        [Required, StringLength(9)] public string PayingBkCod { get; set; } = null!;
        [Required, StringLength(16)] public string DrwrAcctNo { get; set; } = null!;
    }
    public class RemoveOrgAccountRequest
    {
        public long OrganizationId { get; set; }
        public long Id { get; set; }
    }
    public class UpsertSignerRequest
    {
        public long OrganizationId { get; set; }
        [Required] public string SignerUserName { get; set; } = null!;
        [StringLength(50)] public string? RoleLabel { get; set; }
        public decimal? AmountLimit { get; set; }
        public bool CanInitiate { get; set; } = true;
        public int? DefaultOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Organization / signer-roster administration. Creating an organization needs the platform role
    /// named by "SequentialSigning:PlatformAdminRole" (default "Admin"); managing accounts and signers of
    /// an organization is done by that organization's own account (Organization.OrgUserId).
    /// </summary>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class OrganizationController : ControllerBase
    {
        private readonly Identity_DbContext _db;
        private readonly UserManager<Custom_IdentityUser> _users;
        private readonly IConfiguration _cfg;

        public OrganizationController(Identity_DbContext db, UserManager<Custom_IdentityUser> users, IConfiguration cfg)
        { _db = db; _users = users; _cfg = cfg; }

        private async Task<Custom_IdentityUser?> Me() =>
            string.IsNullOrEmpty(User?.Identity?.Name) ? null : await _users.FindByNameAsync(User.Identity!.Name!);

        private async Task<bool> IsOrgAdmin(long orgId, Custom_IdentityUser me, CancellationToken ct = default) =>
            await _db.Organizations.AnyAsync(o => o.Id == orgId && o.OrgUserId == me.Id && o.IsActive, ct);

        /// <summary>Organizations this account administers (Organizations.OrgUserId == caller), each
        /// with its active accounts and signer roster. The org's own admin account (e.g. the seed
        /// script's OrgAdmin001) is deliberately NOT also a signer, so it has no row in
        /// OrganizationSigners and therefore never shows up via SequentialSigningController.
        /// MyOrganizations (which only covers orgs where the caller is a signer) - this is the admin-
        /// side equivalent, letting an org-admin-only account discover which org(s) it manages without
        /// needing the seed script or direct DB access.</summary>
        [HttpGet]
        public async Task<ActionResult> MyAdminOrganizations(CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            var orgs = await _db.Organizations.Where(o => o.OrgUserId == me.Id && o.IsActive)
                .Select(o => new { o.Id, o.OrgCode, o.Name }).ToListAsync(ct);

            var result = new List<object>();
            foreach (var o in orgs)
            {
                var accounts = await _db.OrganizationAccounts.Where(a => a.OrganizationId == o.Id && a.IsActive)
                    .Select(a => new { a.Id, a.PayingBkCod, a.DrwrAcctNo }).ToListAsync(ct);
                var signers = await (from s in _db.OrganizationSigners
                                      join u in _db.Users on s.UserId equals u.Id
                                      where s.OrganizationId == o.Id && s.IsActive
                                      orderby s.DefaultOrder == null, s.DefaultOrder
                                      select new { s.UserId, u.UserName, s.RoleLabel, s.AmountLimit, s.CanInitiate, s.DefaultOrder })
                    .ToListAsync(ct);
                result.Add(new { o.Id, o.OrgCode, o.Name, Accounts = accounts, Signers = signers });
            }
            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult> Create([FromBody] CreateOrganizationRequest req, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            string role = _cfg["SequentialSigning:PlatformAdminRole"] ?? "Admin";
            if (!await _users.IsInRoleAsync(me, role)) return StatusCode(403, $"需要 {role} 角色才能建立組織。");
            var orgUser = await _users.FindByNameAsync(req.OrgUserName);
            if (orgUser == null) return BadRequest("找不到組織帳號。");
            if (await _db.Organizations.AnyAsync(o => o.OrgCode == req.OrgCode, ct)) return Conflict("組織代碼已存在。");
            var org = new Organization { OrgCode = req.OrgCode, Name = req.Name, OrgUserId = orgUser.Id };
            _db.Organizations.Add(org);
            await _db.SaveChangesAsync(ct);
            return Ok(new { org.Id, org.OrgCode, org.Name });
        }

        [HttpPost]
        public async Task<ActionResult> AddAccount([FromBody] AddOrgAccountRequest req, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            if (!await IsOrgAdmin(req.OrganizationId, me, ct)) return StatusCode(403, "只有組織管理帳號可以管理帳戶。");

            // Same org already has this exact pair on record (active now, or previously removed)?
            var existing = await _db.OrganizationAccounts.FirstOrDefaultAsync(a =>
                a.OrganizationId == req.OrganizationId && a.PayingBkCod == req.PayingBkCod && a.DrwrAcctNo == req.DrwrAcctNo, ct);
            if (existing != null)
            {
                if (existing.IsActive) return Conflict("此帳號已存在於本組織。");
                existing.IsActive = true;
                await _db.SaveChangesAsync(ct);
                return Ok();
            }

            // A different, still-active organization already holds this pair?
            if (await _db.OrganizationAccounts.AnyAsync(a =>
                a.IsActive && a.PayingBkCod == req.PayingBkCod && a.DrwrAcctNo == req.DrwrAcctNo, ct))
                return Conflict("此帳號已綁定於某組織。");

            _db.OrganizationAccounts.Add(new OrganizationAccount
            { OrganizationId = req.OrganizationId, PayingBkCod = req.PayingBkCod, DrwrAcctNo = req.DrwrAcctNo });
            await _db.SaveChangesAsync(ct);
            return Ok();
        }

        /// <summary>Removes (soft-deactivates) one payment account from an organization. Not a hard
        /// delete - matches the pattern already used for signers via UpsertSigner's IsActive flag -
        /// so history stays intact and the (PayingBkCod, DrwrAcctNo) pair becomes available again for
        /// AddAccount, whether back onto this same organization or onto a different one.</summary>
        [HttpPost]
        public async Task<ActionResult> RemoveAccount([FromBody] RemoveOrgAccountRequest req, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            if (!await IsOrgAdmin(req.OrganizationId, me, ct)) return StatusCode(403, "只有組織管理帳號可以管理帳戶。");
            var account = await _db.OrganizationAccounts.FirstOrDefaultAsync(a =>
                a.Id == req.Id && a.OrganizationId == req.OrganizationId, ct);
            if (account == null) return NotFound("找不到此帳戶。");
            account.IsActive = false;
            await _db.SaveChangesAsync(ct);
            return Ok();
        }

        /// <summary>Adds or updates one member (role, amount limit, default order). A person may be a member of many organizations.</summary>
        [HttpPost]
        public async Task<ActionResult> UpsertSigner([FromBody] UpsertSignerRequest req, CancellationToken ct = default)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            if (!await IsOrgAdmin(req.OrganizationId, me, ct)) return StatusCode(403, "只有組織管理帳號可以管理簽署人。");
            var user = await _users.FindByNameAsync(req.SignerUserName);
            if (user == null) return BadRequest("找不到簽署人帳號。");
            if (req.AmountLimit is < 0) return BadRequest("簽署額度不可為負。");

            if (req.DefaultOrder != null && await _db.OrganizationSigners.AnyAsync(s =>
                    s.OrganizationId == req.OrganizationId && s.IsActive && s.DefaultOrder == req.DefaultOrder && s.UserId != user.Id, ct))
                return Conflict("此預設順序已被其他成員使用。");

            var row = await _db.OrganizationSigners.FirstOrDefaultAsync(s => s.OrganizationId == req.OrganizationId && s.UserId == user.Id, ct);
            if (row == null)
            {
                row = new OrganizationSigner { OrganizationId = req.OrganizationId, UserId = user.Id };
                _db.OrganizationSigners.Add(row);
            }
            row.RoleLabel = req.RoleLabel; row.AmountLimit = req.AmountLimit; row.CanInitiate = req.CanInitiate;
            row.DefaultOrder = req.DefaultOrder; row.IsActive = req.IsActive;
            await _db.SaveChangesAsync(ct);
            return Ok();
        }
    }
}
