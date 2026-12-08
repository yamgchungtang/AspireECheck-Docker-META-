using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NIAdminV1.OutputModels;
using NLog;
using System.IdentityModel.Tokens.Jwt;
using static NIAdminV1.InputModels.InputLoginDt;

namespace NIAdminV1.Controllers;

/// <summary>登入 HTTP 邊界：驗證交由 Service；處理 Cookie、CSRF、操作授權及完成後稽核。</summary>
[Route("/api/[controller]/[action]")]
[Produces("application/json")]
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class LoginController : NIController
{
    private readonly ILoginService _login;
    private readonly Identity_DbContext _context;
    private readonly IYTBConfig _config;
    private readonly IAntiforgery _antiforgery;
    private readonly Logger _logger = LogManager.GetCurrentClassLogger();
    private const string CookieName = "bc_access_token";

    public LoginController(ILoginService login, Identity_DbContext context, IYTBConfig config, IAntiforgery antiforgery)
    {
        _login = login;
        _context = context;
        _config = config;
        _antiforgery = antiforgery;
    }

    /// <summary>Cookie 異動及 Cookie 登入需要 CSRF；不可用任意 Bearer 字串繞過。</summary>
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        bool unsafeMethod = !HttpMethods.IsGet(Request.Method) && !HttpMethods.IsHead(Request.Method) && !HttpMethods.IsOptions(Request.Method);
        bool cookieLogin = context.ActionDescriptor.RouteValues.TryGetValue("action", out var action) && action == nameof(LoginCookie);
        bool cookieAuth = HttpContext.Items["AuthTokenSource"] as string == "Cookie" ||
            (Request.Cookies.ContainsKey(CookieName) && string.IsNullOrWhiteSpace(Request.Headers.Authorization));
        if (unsafeMethod && (cookieLogin || cookieAuth))
        {
            try { await _antiforgery.ValidateRequestAsync(HttpContext); }
            catch (AntiforgeryValidationException)
            {
                context.Result = StatusCode(403, new Result_Model { errorCode = "403", message = "CSRF 驗證失敗" });
                return;
            }
        }
        var executed = await next();
        if (executed.Exception is not null && !executed.ExceptionHandled)
        {
            _logger.Error("LoginController failed ({0}).", executed.Exception.GetType().Name);
            executed.ExceptionHandled = true;
            executed.Result = StatusCode(500, new Result_Model { errorCode = "9", message = "系統出錯，請通知管理員" });
        }
    }

    /// <summary>瀏覽器先取得本 API 的 CSRF Token，再送入 X-CSRF-TOKEN。</summary>
    [HttpGet, AllowAnonymous]
    public IActionResult CsrfToken()
    {
        Response.Headers.CacheControl = "no-store";
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { requestToken = tokens.RequestToken, headerName = "X-CSRF-TOKEN" });
    }

    /// <summary>Bearer 用戶端登入；只回傳 JWT，不寫登入 Cookie。</summary>
    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<LoginResult_Model>> Login(InputLoginDt login, CancellationToken ct = default)
    {
        var result = await _login.Login(login);
        await RecordAsync(nameof(Login), login.UserName, result, ct);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    /// <summary>與一般登入共用限制；成功才寫 Cookie，期限與 JWT 相同。</summary>
    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<LoginResult_Model>> LoginCookie(InputLoginDt login, CancellationToken ct = default)
    {
        var result = await _login.Login(login);
        if (result.errorCode == "0") SetCookie(result.token); else ClearCookie();
        await RecordAsync(nameof(LoginCookie), login.UserName, result, ct);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<LoginResult_Model>> SpecialLogin(UserConfirmData userData, CancellationToken ct = default)
    {
        var result = await _login.SpecialLogin(userData);
        await RecordAsync(nameof(SpecialLogin), userData.userID, result, ct);
        return Ok(result);
    }



    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<LoginResult_Model>> SsoLogin(SsoLoginRequest request, CancellationToken ct = default)
    {
        var result = await _login.LoginSso(request.IdToken, request.Provider);
        // LoginService 在解析出對應的 Custom_IdentityUser 後，會把 UserName 寫入 HttpContext.Items
        // （SSO 請求本身沒有表單 UserName 可直接記錄），供這裡的稽核紀錄以 Index1 記下，
        // 讓 LastOKActionSince／OwnTraces 的 Index1 == username 比對能命中 SSO 登入活動
        // （與 Login/LoginCookie 的匿名登入紀錄同一套比對方式，P_Name 在登入嘗試階段本來就是 null）。
        string? ssoUserName = HttpContext.Items["SsoResolvedUserName"] as string;
        await RecordAsync(nameof(SsoLogin), ssoUserName ?? request.Provider, result, ct);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    /// <summary>與 SsoLogin 相同的帳號檢查，另外依使用者是否具 JWTRefresh 角色發出可更新的 Token。</summary>
    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<RefreshResult_Model>> SsoLoginEx(SsoLoginRequest request, CancellationToken ct = default)
    {
        var result = await _login.LoginSsoEx(request.IdToken, request.Provider);
        string? ssoUserName = HttpContext.Items["SsoResolvedUserName"] as string;
        await RecordAsync(nameof(SsoLoginEx), ssoUserName ?? request.Provider, result, ct);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    public class SsoLoginRequest
    {
        public string IdToken { get; set; } = null!;
        public string Provider { get; set; } = "ADFS";
    }

    [HttpPost]
    public async Task<ActionResult<Result_Model>> Logout(CancellationToken ct = default)
    {
        var result = await _login.Logout();
        await RecordAsync(nameof(Logout), User.Identity?.Name, result, ct);
        return Ok(result);
    }

    /// <summary>特殊登出只登出，不再刪除使用者。</summary>
    [HttpPost]
    public async Task<ActionResult<Result_Model>> SpecialLogout(CancellationToken ct = default)
    {
        var result = await _login.Logout();
        await RecordAsync(nameof(SpecialLogout), User.Identity?.Name, result, ct);
        return Ok(result);
    }

    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<RefreshResult_Model>> LoginEx(InputLoginDt model, CancellationToken ct = default)
    {
        var result = await _login.LoginEx(model);
        await RecordAsync(nameof(LoginEx), model.UserName, result, ct);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<RefreshResult_Model>> RefreshToken(TokenModel? tokenModel, CancellationToken ct = default)
    {
        var result = await _login.RefreshToken(tokenModel);
        // 只有既有 Cookie 流程才更新 Cookie；一般 Bearer 呼叫不產生 Cookie。
        if (HttpContext.Items["AuthTokenSource"] as string == "Cookie")
        {
            if (result.errorCode == "0") SetCookie(result.token); else ClearCookie();
        }
        await RecordAsync(nameof(RefreshToken), User.Identity?.Name, result, ct);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpPost]
    public LoginResult_Model LoginCheck() => new() { errorCode = "0", message = "已登入" };

    [HttpPost]
    public async Task<ActionResult<Result_Model>> Revoke(string username, CancellationToken ct = default)
    {
        if (!CanAccess(username)) return Forbid();
        await _context.Users.Where(u => u.UserName == username)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.RefreshToken, (string?)null), ct);
        await RecordAsync(nameof(Revoke), username, Done(), ct);
        if (username == User.Identity?.Name) ClearCookie();
        return Ok(Done());
    }

    [HttpPost, Authorize(Roles = "uu")]
    public async Task<ActionResult<Result_Model>> RevokeAll(CancellationToken ct = default)
    {
        await _context.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.RefreshToken, (string?)null), ct);
        ClearCookie();
        await RecordAsync(nameof(RevokeAll), User.Identity?.Name, Done(), ct);
        return Ok(Done());
    }

    [HttpPost, Authorize(Roles = "uu")]
    public async Task<ActionResult<Result_Model>> ClearAllUserSession(CancellationToken ct = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await _context.UserSessions.ExecuteDeleteAsync(ct);
        await _context.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.RefreshToken, (string?)null), ct);
        await transaction.CommitAsync(ct);
        await RecordAsync(nameof(ClearAllUserSession), User.Identity?.Name, Done(), ct);
        return Ok(Done());
    }

    [HttpPost]
    public async Task<ActionResult<Result_Model>> ClearAUserSession(string userName, CancellationToken ct = default)
    {
        if (!CanAccess(userName)) return Forbid();
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await _context.UserSessions.Where(s => _context.Users.Any(u => u.Id == s.UserId && u.UserName == userName)).ExecuteDeleteAsync(ct);
        await _context.Users.Where(u => u.UserName == userName).ExecuteUpdateAsync(s => s.SetProperty(u => u.RefreshToken, (string?)null), ct);
        await transaction.CommitAsync(ct);
        await RecordAsync(nameof(ClearAUserSession), userName, Done(), ct);
        return Ok(Done());
    }

    /// <summary>僅供排程反射呼叫，不公開為 HTTP API。</summary>
    [NonAction, Scheduled("0/30 * * * * ?")]
    public async Task<Result_Model> ScheduledLogout()
    {
        if (!int.TryParse(_config["ActionIdleTimeSecond"], out int globalDefaultSeconds) || globalDefaultSeconds <= 0)
            return new() { errorCode = "9", message = "無效的閒置時間設定" };
        try
        {
            var now = DateTimeOffset.UtcNow;
            // 每個 Session 可能有自己的 IdleTimeoutSeconds 覆寫值（登入時從 "NISessionIdle" claim 寫入，
            // 見 LoginService.LoginCore），因此無法再用單一 since 條件下推到查詢。UserSessions 每個追蹤中
            // 的登入只有一筆，在記憶體中逐筆判斷即可。
            var sessions = await _context.UserSessions.AsNoTracking().ToListAsync();
            foreach (var session in sessions)
            {
                int seconds = session.IdleTimeoutSeconds is > 0 ? session.IdleTimeoutSeconds.Value : globalDefaultSeconds;
                var since = now.AddSeconds(-seconds);
                // LastActive 是登入的保底時間，避免尚未寫稽核時立刻清除新 Session。
                if (session.LastActive >= since) continue;

                string? username = await _context.Users.Where(u => u.Id == session.UserId).Select(u => u.UserName).FirstOrDefaultAsync();
                if (username is null || await LastOKActionInSeconds(_context, seconds, username) is null)
                    await _context.UserSessions.Where(s => s.SessionId == session.SessionId && s.LastActive < since).ExecuteDeleteAsync();
            }
            return Done();
        }
        catch (Exception ex)
        {
            _logger.Error("ScheduledLogout failed ({0}).", ex.GetType().Name);
            return new() { errorCode = "9", message = "清理登入狀態失敗" };
        }
    }

    [HttpGet]
    public Task<ActionResult<DateTimeOffset?>> LastOKLogin(string? username = "", CancellationToken ct = default) => TraceTime(username, loginOnly: true, ct: ct);
    [HttpGet]
    public Task<ActionResult<DateTimeOffset?>> LastLogin(string? username = "", CancellationToken ct = default) => TraceTime(username, loginOnly: true, successOnly: false, ct: ct);
    [HttpGet]
    public Task<ActionResult<DateTimeOffset?>> LastLoginSameIP(string? username = "", CancellationToken ct = default) => TraceTime(username, loginOnly: true, successOnly: false, sameIP: true, ct: ct);
    [HttpGet]
    public Task<ActionResult<DateTimeOffset?>> LastLogout(string? username = "", CancellationToken ct = default) => TraceTime(username, logoutOnly: true, ct: ct);
    [HttpGet]
    public Task<ActionResult<DateTimeOffset?>> LastOKAction(string? username = "", CancellationToken ct = default) => TraceTime(username, ct: ct);
   
    [HttpGet]
    public async Task<ActionResult<DateTimeOffset?>> LastOKActionInDays(int nDays = 30, string? username = "", CancellationToken ct = default)
    {
        var res = await TraceTime(username, days: nDays, ct: ct);
        if (res.Value is null)
        {
            DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
            var query = _context.Users.Where(e => e.UserName.Equals(username) && e.Udate.CompareTo(dtBegin.ToString("yyyyMMdd")) >= 0);

            if (query.Count() > 0)
                return DateTimeOffset.ParseExact(query.First().Udate, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        }
        return res;
    }

    [HttpGet]
    public Task<ActionResult<DateTimeOffset?>> LastOKActionSameIPInDays(int nDays = 30, string? username = "", CancellationToken ct = default) => TraceTime(username, days: nDays, sameIP: true, ct: ct);
    [HttpGet]
    public Task<ActionResult<DateTimeOffset?>> LastOKActionSameIPandPortInDays(int nDays = 30, string? username = "", CancellationToken ct = default) => TraceTime(username, days: nDays, sameIP: true, samePort: true, ct: ct);
    [HttpGet]
    public async Task<ActionResult<double?>> IdleActionSameIPInDays(int nDays = 30, string? username = "", string Req_RemoteIP = "", CancellationToken ct = default)
    {
        username = string.IsNullOrWhiteSpace(username) ? User.Identity?.Name : username;
        if (!CanAccess(username)) return Forbid();
        if (nDays < 0 || nDays > 36500) return BadRequest();
        string ip = string.IsNullOrEmpty(Req_RemoteIP) ? Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "" : Req_RemoteIP;
        var since = DateTimeOffset.UtcNow.AddDays(-nDays);
        var time = await OwnTraces(_context, username!).Where(t => t.Req_Timestamp >= since && t.Req_RemoteIP == ip && (t.Res_Code == "0" || t.Res_Code == "200"))
            .OrderByDescending(t => t.Req_Timestamp).Select(t => t.Req_Timestamp).FirstOrDefaultAsync(ct);
        return Ok(time.HasValue ? (double?)(DateTimeOffset.UtcNow - time.Value).TotalSeconds : null);
    }

    [NonAction]
    public Task<DateTimeOffset?> LastOKActionInSeconds(Identity_DbContext context, int nSeconds = 1800, string? username = "")
    {
        if (string.IsNullOrWhiteSpace(username) || nSeconds < 0) return Task.FromResult<DateTimeOffset?>(null);
        var since = DateTimeOffset.UtcNow.AddSeconds(-nSeconds);
        return OwnTraces(context, username).Where(t => t.Req_Timestamp >= since && (t.Res_Code == "0" || t.Res_Code == "200"))
            .OrderByDescending(t => t.Req_Timestamp).Select(t => t.Req_Timestamp).FirstOrDefaultAsync();
    }

    private async Task<ActionResult<DateTimeOffset?>> TraceTime(string? username, bool loginOnly = false, bool logoutOnly = false,
        bool successOnly = true, int? days = null, bool sameIP = false, bool samePort = false, CancellationToken ct = default)
    {
        username = string.IsNullOrWhiteSpace(username) ? User.Identity?.Name : username;
        if (!CanAccess(username)) return Forbid();
        if (days < 0 || days > 36500) return BadRequest();
        var query = OwnTraces(_context, username!);
        if (loginOnly) query = query.Where(t => t.ActionName == "Login" || t.ActionName == "LoginCookie" || t.ActionName == "LoginEx" || t.ActionName == "SpecialLogin" || t.ActionName == "SsoLogin" || t.ActionName == "SsoLoginEx");
        if (logoutOnly) query = query.Where(t => t.ActionName == "Logout" || t.ActionName == "SpecialLogout");
        if (successOnly) query = query.Where(t => t.Res_Code == "0" || t.Res_Code == "200");
        if (days.HasValue) { var since = DateTimeOffset.UtcNow.AddDays(-days.Value); query = query.Where(t => t.Req_Timestamp >= since); }
        if (sameIP) { var ip = HttpContext.Connection.RemoteIpAddress?.ToString(); query = query.Where(t => t.Req_RemoteIP == ip); }
        if (samePort) { var port = HttpContext.Connection.RemotePort.ToString(); query = query.Where(t => t.Req_RemotePort == port); }
        return Ok(await query.OrderByDescending(t => t.Req_Timestamp).Select(t => t.Req_Timestamp).FirstOrDefaultAsync(ct));
    }

    private static IQueryable<ControllerTrace> OwnTraces(Identity_DbContext context, string username)
    {
        var now = DateTimeOffset.UtcNow;
        return context.ControllerTraces.AsNoTracking().Where(t => t.Req_Timestamp <= now &&
            (t.P_Name == username || ((t.P_Name == null || t.P_Name == "") && t.Index1 == username &&
             (t.ActionName == "Login" || t.ActionName == "LoginCookie" || t.ActionName == "LoginEx" || t.ActionName == "SpecialLogin" ||
              t.ActionName == "SsoLogin" || t.ActionName == "SsoLoginEx"))));
    }

    private bool CanAccess(string? username) => !string.IsNullOrWhiteSpace(username) &&
        User.Identity?.IsAuthenticated == true && (User.IsInRole("uu") || string.Equals(username, User.Identity.Name, StringComparison.Ordinal));
    private static Result_Model Done() => new() { errorCode = "0", message = "操作成功" };

    private void SetCookie(string token)
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            Path = "/", HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax,
            Expires = new DateTimeOffset(DateTime.SpecifyKind(jwt.ValidTo, DateTimeKind.Utc)), IsEssential = true
        });
    }
    private void ClearCookie() => Response.Cookies.Delete(CookieName, new CookieOptions { Path = "/", Secure = true, SameSite = SameSiteMode.Lax });

    private async Task RecordAsync(string action, string? target, Result_Model result, CancellationToken ct = default)
    {
        // 只在完成後記錄結果，不將密碼、Token 或客戶端 Uid 視為稽核身分／IP。
        bool loginAttempt = action is nameof(Login) or nameof(LoginCookie) or nameof(LoginEx) or nameof(SpecialLogin) or nameof(SsoLogin) or nameof(SsoLoginEx);
        var trace = new ControllerTrace
        {
            ControllerName = "Login", ActionName = action, Index1 = target,
            P_Name = loginAttempt ? null : User.Identity?.IsAuthenticated == true ? User.Identity.Name : null,
            P_IsAuthenticated = loginAttempt ? result.errorCode == "0" : User.Identity?.IsAuthenticated, Req_Timestamp = DateTimeOffset.UtcNow,
            Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString(), Req_RemotePort = HttpContext.Connection.RemotePort.ToString(),
            Req_Path = Request.Path, Req_Method = Request.Method, Res_Code = result.errorCode, Res_Note = result.message
        };
        try { _context.ControllerTraces.Add(trace); await _context.SaveChangesAsync(ct); }
        catch (Exception ex) { _logger.Error("Login audit failed ({0}).", ex.GetType().Name); }
        finally { _context.Entry(trace).State = EntityState.Detached; }
    }
}
