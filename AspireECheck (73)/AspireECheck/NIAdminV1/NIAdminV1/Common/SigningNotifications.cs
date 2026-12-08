using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using System.Net;
using System.Net.Mail;

namespace NIAdminV1.Common
{
    /// <summary>
    /// SignalR hub for sequential-signing notifications. Each connection joins the group "user:{AspNetUsers.Id}"
    /// (resolved from the JWT's user name), so the server can push to a person without depending on which
    /// claim type carries the id. The JWT is read from the Authorization header, the bc_access_token cookie, or
    /// (for browser WebSockets) the access_token query string - see Program.cs.
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SigningHub : Hub
    {
        public const string Path = "/hubs/signing";
        public static string GroupOf(string userId) => "user:" + userId;

        private readonly UserManager<Custom_IdentityUser> _users;
        public SigningHub(UserManager<Custom_IdentityUser> users) { _users = users; }

        public override async Task OnConnectedAsync()
        {
            var name = Context.User?.Identity?.Name;
            var u = string.IsNullOrEmpty(name) ? null : await _users.FindByNameAsync(name);
            if (u != null) await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(u.Id));
            await base.OnConnectedAsync();
        }
    }

    /// <summary>Persists the in-app notification, then pushes it (SignalR) and e-mails it. Never throws.</summary>
    public class SigningNotifier : ISigningNotifier
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly IHubContext<SigningHub> _hub;
        private readonly IConfiguration _cfg;
        private readonly ILogger<SigningNotifier> _log;

        public SigningNotifier(IServiceScopeFactory scopes, IHubContext<SigningHub> hub, IConfiguration cfg, ILogger<SigningNotifier> log)
        { _scopes = scopes; _hub = hub; _cfg = cfg; _log = log; }

        public async Task NotifyAsync(UserNotification n)
        {
            // Own scope + DbContext: the caller's context may be mid-transaction or already disposed.
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<Custom_IdentityUser>>();

                db.UserNotifications.Add(n);
                await db.SaveChangesAsync();

                try
                {
                    await _hub.Clients.Group(SigningHub.GroupOf(n.UserId)).SendAsync("Notify", new
                    { n.Id, n.Type, n.Title, n.Body, n.SigningRequestId, n.CreatedAt });
                    n.PushedAt = DateTimeOffset.UtcNow;
                }
                catch (Exception ex) { _log.LogWarning(ex, "SignalR push failed for notification {Id}", n.Id); }

                var user = await users.FindByIdAsync(n.UserId);
                if (user != null && !string.IsNullOrWhiteSpace(user.Email) && await TrySendEmailAsync(user.Email!, n))
                    n.EmailSentAt = DateTimeOffset.UtcNow;

                db.UserNotifications.Update(n);
                await db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "NotifyAsync failed for user {User} ({Type})", n.UserId, n.Type);
            }
        }

        private async Task<bool> TrySendEmailAsync(string to, UserNotification n)
        {
            string? host = _cfg["Smtp:Host"];
            if (string.IsNullOrWhiteSpace(host)) return false;   // e-mail not configured
            try
            {
                string link = string.IsNullOrWhiteSpace(_cfg["SequentialSigning:WebBaseUrl"]) || n.SigningRequestId == null
                    ? "" : $"\n\n{_cfg["SequentialSigning:WebBaseUrl"]!.TrimEnd('/')}/signing/{n.SigningRequestId}";
                using var client = new SmtpClient(host, _cfg.GetValue("Smtp:Port", 587))
                {
                    EnableSsl = _cfg.GetValue("Smtp:EnableSsl", true),
                };
                if (!string.IsNullOrWhiteSpace(_cfg["Smtp:User"]))
                    client.Credentials = new NetworkCredential(_cfg["Smtp:User"], _cfg["Smtp:Password"]);
                using var mail = new MailMessage(_cfg["Smtp:From"] ?? _cfg["Smtp:User"] ?? "noreply@localhost", to)
                {
                    Subject = n.Title,
                    Body = (n.Body ?? "") + link,
                };
                await client.SendMailAsync(mail);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "E-mail to {To} failed for notification {Id}", to, n.Id);
                return false;
            }
        }
    }

    /// <summary>
    /// Expires overdue signing requests, and re-notifies a signer who has been waiting too long.
    ///
    /// Previously a self-looping BackgroundService (its own while loop + Task.Delay), which forced
    /// niadminv1-api to stay at a single replica so the sweep wouldn't duplicate-fire (and duplicate
    /// reminder notifications) across replicas. Now a plain scoped service with a single callable
    /// RunSweepAsync, invoked externally on the same cadence by Controllers/InternalMaintenanceController.cs
    /// (see the "scheduler" service in docker-stack.swarm.yml) - niadminv1-api no longer runs any
    /// scheduler in-process.
    /// </summary>
    public class SigningMaintenanceService
    {
        private readonly SequentialSigningService _svc;
        private readonly Identity_DbContext _db;
        private readonly ISigningNotifier _notifier;
        private readonly IConfiguration _cfg;
        private readonly ILogger<SigningMaintenanceService> _log;

        public SigningMaintenanceService(
            SequentialSigningService svc,
            Identity_DbContext db,
            ISigningNotifier notifier,
            IConfiguration cfg,
            ILogger<SigningMaintenanceService> log)
        {
            _svc = svc;
            _db = db;
            _notifier = notifier;
            _cfg = cfg;
            _log = log;
        }

        /// <summary>Was the BackgroundService's loop body, on a "SequentialSigning:SweepMinutes" (default 5) interval.</summary>
        public async Task RunSweepAsync(CancellationToken ct = default)
        {
            try
            {
                int expired = await _svc.SweepExpiredAsync();
                if (expired > 0) _log.LogInformation("Expired {N} signing requests", expired);

                var hours = _cfg.GetValue("SequentialSigning:ReminderHours", 24);
                var cutoff = DateTimeOffset.UtcNow.AddHours(-hours);
                var waiting = await _db.SigningRequests.Include(r => r.Steps).Include(r => r.Organization)
                    .Where(r => r.Status == SigningRequestStatus.AwaitingSignatures && r.ExpiresAt > DateTimeOffset.UtcNow)
                    .ToListAsync(ct);
                foreach (var r in waiting)
                {
                    var step = r.Steps.FirstOrDefault(s => s.Order == r.NextStepIndex);
                    if (step == null) continue;
                    bool recently = await _db.UserNotifications.AnyAsync(x =>
                        x.UserId == step.SignerUserId && x.SigningRequestId == r.Id && x.CreatedAt > cutoff, ct);
                    if (recently) continue;
                    await _notifier.NotifyAsync(new UserNotification
                    {
                        UserId = step.SignerUserId, Type = "Reminder", SigningRequestId = r.Id,
                        Title = $"提醒：{r.Organization.Name} 支票 {r.CheckNo}（{r.Amount:N0}）仍待您簽署",
                        Body = $"逾期時間 {r.ExpiresAt:yyyy-MM-dd HH:mm}。",
                    });
                }
            }
            catch (Exception ex) { _log.LogError(ex, "Signing maintenance pass failed"); }
        }
    }

    /// <summary>In-app inbox for notifications (the SignalR push is just the live edge of this list).</summary>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class NotificationController : ControllerBase
    {
        private readonly Identity_DbContext _db;
        private readonly UserManager<Custom_IdentityUser> _users;
        public NotificationController(Identity_DbContext db, UserManager<Custom_IdentityUser> users) { _db = db; _users = users; }

        private async Task<Custom_IdentityUser?> Me() =>
            string.IsNullOrEmpty(User?.Identity?.Name) ? null : await _users.FindByNameAsync(User.Identity!.Name!);

        [HttpGet]
        public async Task<ActionResult> List(bool unreadOnly = false, int take = 50)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            var q = _db.UserNotifications.Where(n => n.UserId == me.Id);
            if (unreadOnly) q = q.Where(n => n.ReadAt == null);
            return Ok(await q.OrderByDescending(n => n.CreatedAt).Take(Math.Clamp(take, 1, 200))
                .Select(n => new { n.Id, n.Type, n.Title, n.Body, n.SigningRequestId, n.CreatedAt, n.ReadAt }).ToListAsync());
        }

        [HttpGet]
        public async Task<ActionResult> UnreadCount()
        {
            var me = await Me(); if (me == null) return Unauthorized();
            return Ok(await _db.UserNotifications.CountAsync(n => n.UserId == me.Id && n.ReadAt == null));
        }

        [HttpPost]
        public async Task<ActionResult> MarkRead([FromBody] List<long> ids)
        {
            var me = await Me(); if (me == null) return Unauthorized();
            var rows = await _db.UserNotifications.Where(n => n.UserId == me.Id && ids.Contains(n.Id) && n.ReadAt == null).ToListAsync();
            foreach (var n in rows) n.ReadAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
            return Ok(rows.Count);
        }
    }
}
