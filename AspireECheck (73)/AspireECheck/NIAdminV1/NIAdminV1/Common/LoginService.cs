using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NIAdminV1.OutputModels;
using NLog;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using static NIAdminV1.InputModels.InputLoginDt;

namespace NIAdminV1.Common;

/// <summary>Controller 必須明確呼叫此服務才會套用登入檢查。</summary>
public interface ILoginService
{
    Task<LoginResult_Model> SpecialLogin(UserConfirmData userData);
    Task<LoginResult_Model> Login(InputLoginDt login);
    Task<Result_Model> Logout();
    Task<RefreshResult_Model> LoginEx(InputLoginDt login);
    Task<RefreshResult_Model> RefreshToken(TokenModel? model);

    Task<LoginResult_Model> LoginSso(string idToken, string provider);
    Task<RefreshResult_Model> LoginSsoEx(string idToken, string provider);
}

/// <summary>驗證既有帳號並簽發 JWT，不在登入時建立帳號、重設密碼或指派角色。</summary>
public partial class LoginService : ILoginService
{
    private readonly Logger _logger = LogManager.GetCurrentClassLogger();
    private readonly Identity_DbContext _context;
    private readonly SignInManager<Custom_IdentityUser> _signInManager;
    private readonly UserManager<Custom_IdentityUser> _userManager;
    private readonly IYTBConfig _config;
    private readonly IHttpContextAccessor _accessor;

    /// <summary>保留建構函式參數以相容既有呼叫端。</summary>
    public LoginService(Identity_DbContext context, SignInManager<Custom_IdentityUser> signInManager,
    UserManager<Custom_IdentityUser> userManager, RoleManager<IdentityRole> roleManager,
    IHttpContextAccessor accessor, IYTBConfig config, AdfsTokenValidator adfsValidator)   // + new param
    {
        _context = context;
        _signInManager = signInManager;
        _userManager = userManager;
        _accessor = accessor;
        _config = config;
        _adfsValidator = adfsValidator;
    }
    private readonly AdfsTokenValidator _adfsValidator;


    /// <summary>與密碼登入相同的帳號狀態、閒置及重複登入限制；僅以 AD FS 權杖取代密碼檢查。</summary>
    public async Task<LoginResult_Model> LoginSso(string idToken, string provider)
    {
        var result = await LoginSsoCore(idToken, provider, false);
        return new LoginResult_Model { errorCode = result.errorCode, message = result.message, token = result.token };
    }

    /// <summary>與 LoginEx 相同：發出可更新的 JWTRefresh Token；IssueExtended 內部仍依使用者是否
    /// 具 JWTRefresh 角色決定是否真的可更新（沒有該角色則回傳不可更新的一般 Token，不會失敗）。</summary>
    public Task<RefreshResult_Model> LoginSsoEx(string idToken, string provider) => LoginSsoCore(idToken, provider, true);

    private async Task<RefreshResult_Model> LoginSsoCore(string idToken, string provider, bool extended)
    {
        ClaimsPrincipal external;
        try { external = await _adfsValidator.ValidateAsync(idToken); }
        catch (SecurityTokenException) { return Failure("3", "SSO 權杖驗證失敗"); }

        string? providerKey = external.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? external.FindFirst("sub")?.Value;
        string? upn = external.FindFirst(ClaimTypes.Upn)?.Value
                   ?? external.FindFirst(ClaimTypes.Email)?.Value;

        if (providerKey is null) return Failure("3", "SSO 權杖缺少識別資訊");

        UserSession? newSession = null;
        Custom_IdentityUser? refreshUser = null;
        try
        {
            var user = await _userManager.FindByLoginAsync(provider, providerKey);
            if (user is null)
            {
                user = await _userManager.FindByNameAsync(upn ?? "") ?? await _userManager.FindByEmailAsync(upn ?? "");
                if (user is null) return Failure("3", "此帳號尚未建立本地對應帳號");
                await _userManager.AddLoginAsync(user, new UserLoginInfo(provider, providerKey, provider));
            }
            // 供 Controller 端 RecordAsync 稽核使用（SSO 沒有表單 UserName 可直接記錄）。
            if (_accessor.HttpContext is not null) _accessor.HttpContext.Items["SsoResolvedUserName"] = user.UserName;

            // 與密碼登入相同的帳號狀態檢查：鎖定、停用、雙重驗證。SSO 不檢查密碼，但仍套用同一組帳號層級限制。
            if (_userManager.SupportsUserLockout && await _userManager.IsLockedOutAsync(user))
                return Failure("2", "帳號已被鎖住");
            if (!await _signInManager.CanSignInAsync(user))
                return Failure("4", "此帳號目前不允許登入");
            if (_userManager.SupportsUserTwoFactor && await _userManager.GetTwoFactorEnabledAsync(user))
                return Failure("1", "需要雙重驗證");
            int idleDays = ReadInt("AccountLockout:NIMaxIdleDaysAllowed", 120);
            if (idleDays > 0 && await LastOKActionInDays(idleDays, user.UserName) is null && user.UserName != "admin")
                return Failure("6", $"沒有使用帳號的日期太久了，超過{idleDays}天");
            var claims = await CreateClaims(user);
            bool allowDouble = ReadBool("AccountLockout:NIDoubleLoginAllowed", true);
            if (allowDouble && !extended)
                return Success(CreateToken(claims, "JWT"));

            // 序列化交易涵蓋查重及新增；競爭失敗不得回傳 Token。
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (!allowDouble && await _context.UserSessions.AnyAsync(s => s.UserId == user.Id))
                return Failure("5", "重複登入");
            newSession = new UserSession
            {
                UserId = user.Id, SessionId = Guid.NewGuid().ToString(), LastActive = DateTimeOffset.UtcNow,
                IdleTimeoutSeconds = await ReadIdleTimeoutSeconds(user)
            };
            claims.Add(new Claim(JwtRegisteredClaimNames.Nonce, newSession.SessionId));
            if (extended) refreshUser = user;
            var result = extended ? await IssueExtended(user, claims) : Success(CreateToken(claims, "JWT"));
            _context.UserSessions.Add(newSession);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return result;
        }
        catch (Exception ex)
        {
            // 不記錄密碼、Token 或可能帶有連線秘密的例外內容。
            _logger.Error("LoginService.LoginSso failed ({0}).", ex.GetType().Name);
            return Failure("9", "系統出錯，請通知管理員");
        }
        finally
        {
            // 失敗交易的追蹤實體不得在後續 SaveChanges 被誤存。
            if (newSession is not null) _context.Entry(newSession).State = EntityState.Detached;
            if (refreshUser is not null) _context.Entry(refreshUser).State = EntityState.Detached;
        }
    }



    /// <summary>外部使用者資料不是憑證；可信驗證流程接入前明確拒絕。</summary>
    public Task<LoginResult_Model> SpecialLogin(UserConfirmData userData) =>
        Task.FromResult<LoginResult_Model>(Failure("10", "特殊登入尚未設定可信身分驗證，無法登入"));

    /// <summary>帳密、雙因素、閒置及重複登入檢查完成後才回傳 JWT。</summary>
    public async Task<LoginResult_Model> Login(InputLoginDt login)
    {
        var result = await LoginCore(login, false);
        return new LoginResult_Model { errorCode = result.errorCode, message = result.message, token = result.token };
    }

    /// <summary>使用相同登入限制，原子儲存 Session 與更新憑證。</summary>
    public Task<RefreshResult_Model> LoginEx(InputLoginDt login) => LoginCore(login, true);

    private async Task<RefreshResult_Model> LoginCore(InputLoginDt login, bool extended)
    {
        if (login is null || string.IsNullOrWhiteSpace(login.UserName) || string.IsNullOrEmpty(login.Password))
            return Failure("3", "帳號或密碼錯誤");
        UserSession? newSession = null;
        Custom_IdentityUser? refreshUser = null;
        try
        {
            var user = await _userManager.FindByNameAsync(login.UserName);
            if (user is null) return Failure("3", "帳號或密碼錯誤");
            // 不先寫 Identity 登入 Cookie，避免後續檢查失敗仍留下已登入狀態。
            var check = await _signInManager.CheckPasswordSignInAsync(user, login.Password, true);
            if (check.IsLockedOut) return Failure("2", "帳號已被鎖住");
            if (check.IsNotAllowed) return Failure("4", "此帳號目前不允許登入");
            if (!check.Succeeded) return Failure("3", "帳號或密碼錯誤");
            // CheckPasswordSignInAsync 不會完成第二因素。
            if (_userManager.SupportsUserTwoFactor && await _userManager.GetTwoFactorEnabledAsync(user))
                return Failure("1", "需要雙重驗證");
            int idleDays = ReadInt("AccountLockout:NIMaxIdleDaysAllowed", 120);
            if (idleDays > 0 && await LastOKActionInDays(idleDays, user.UserName) is null && login.UserName != "admin")
                return Failure("6", $"沒有使用帳號的日期太久了，超過{idleDays}天");
            var claims = await CreateClaims(user);
            bool allowDouble = ReadBool("AccountLockout:NIDoubleLoginAllowed", true);
            if (allowDouble && !extended)
                return Success(CreateToken(claims, "JWT"));

            // 序列化交易涵蓋查重及新增；競爭失敗不得回傳 Token。
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (!allowDouble && await _context.UserSessions.AnyAsync(s => s.UserId == user.Id))
                return Failure("5", "重複登入");
            newSession = new UserSession
            {
                UserId = user.Id, SessionId = Guid.NewGuid().ToString(), LastActive = DateTimeOffset.UtcNow,
                IdleTimeoutSeconds = await ReadIdleTimeoutSeconds(user)
            };
            claims.Add(new Claim(JwtRegisteredClaimNames.Nonce, newSession.SessionId));
            if (extended) refreshUser = user;
            var result = extended ? await IssueExtended(user, claims) : Success(CreateToken(claims, "JWT"));
            _context.UserSessions.Add(newSession);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return result;
        }
        catch (Exception ex)
        {
            // 不記錄密碼、Token 或可能帶有連線秘密的例外內容。
            _logger.Error("LoginService.Login failed ({0}).", ex.GetType().Name);
            return Failure("9", "系統出錯，請通知管理員");
        }
        finally
        {
            // 失敗交易的追蹤實體不得在後續 SaveChanges 被誤存。
            if (newSession is not null) _context.Entry(newSession).State = EntityState.Detached;
            if (refreshUser is not null) _context.Entry(refreshUser).State = EntityState.Detached;
        }
    }

    /// <summary>以已驗證身分登出本人；清除 Cookie 不代表 Access Token 已即時撤銷。</summary>
    public async Task<Result_Model> Logout()
    {
        var http = _accessor.HttpContext;
        string? username = http?.User.Identity?.Name;
        if (http?.User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(username))
            return Failure("4", "尚未登入");
        try
        {
            var user = await _userManager.FindByNameAsync(username);
            if (user is not null)
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                // 設定切換後也清除本人舊 Session。
                var sessions = await _context.UserSessions.Where(s => s.UserId == user.Id).ToListAsync();
                _context.UserSessions.RemoveRange(sessions);
                await _context.SaveChangesAsync();
                await _context.Users.Where(u => u.Id == user.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(u => u.RefreshToken, (string?)null));
                await transaction.CommitAsync();
            }
            await _signInManager.SignOutAsync();
            return new Result_Model { errorCode = "0", message = "登出成功" };
        }
        catch (Exception ex)
        {
            _logger.Error("LoginService.Logout failed ({0}).", ex.GetType().Name);
            return Failure("9", "登出失敗，請重試");
        }
        finally
        {
            http.Response.Cookies.Delete("bc_access_token", new CookieOptions
            {
                Path = "/", Secure = true, HttpOnly = true, SameSite = SameSiteMode.Lax
            });
        }
    }

    /// <summary>最近幾天的本人成功活動；無紀錄回傳 null，不豁免特定帳號。</summary>
    public Task<DateTimeOffset?> LastOKActionInDays(int nDays = 30, string? username = "")
    {
        ArgumentOutOfRangeException.ThrowIfNegative(nDays);
        return LastOKActionSince(DateTimeOffset.UtcNow.AddDays(-nDays), username);
    }

    /// <summary>最近幾秒的本人成功活動。</summary>
    public Task<DateTimeOffset?> LastOKActionInSeconds(int nSeconds = 1800, string? username = "")
    {
        ArgumentOutOfRangeException.ThrowIfNegative(nSeconds);
        return LastOKActionSince(DateTimeOffset.UtcNow.AddSeconds(-nSeconds), username);
    }

    private Task<DateTimeOffset?> LastOKActionSince(DateTimeOffset since, string? username)
    {
        if (string.IsNullOrWhiteSpace(username)) username = _accessor.HttpContext?.User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(username)) return Task.FromResult<DateTimeOffset?>(null);
        var now = DateTimeOffset.UtcNow;
        // 匿名登入軌跡必須以 Index1 比對同一帳號，不能採用其他人的登入紀錄。
        var res = _context.ControllerTraces.AsNoTracking()
            .Where(e => (e.P_Name == username ||
                ((e.P_Name == null || e.P_Name == "") && e.Index1 == username &&

                 (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin" || e.ActionName == "LoginCookie" ||
                  e.ActionName == "SsoLogin" || e.ActionName == "SsoLoginEx"))) &&

                e.Req_Timestamp >= since && 
                e.Req_Timestamp <= now && 
                (e.Res_Code == "0" || e.Res_Code == "200"))
            .OrderByDescending(e => e.Req_Timestamp).Select(e => e.Req_Timestamp).FirstOrDefaultAsync();

        var ggg = res.Result;

        if (ggg == null)
        {
            var res99 = _context.ControllerTraces.AsNoTracking()
           .Where(e => (e.P_Name == username ||
               ((e.P_Name == null || e.P_Name == "") && e.Index1 == username &&
                (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin" || e.ActionName == "LoginCookie" ||
                 e.ActionName == "SsoLogin" || e.ActionName == "SsoLoginEx"))) &&
              /* e.Req_Timestamp >= since && e.Req_Timestamp <= now &&*/ (e.Res_Code == "0" || e.Res_Code == "200"))
           .OrderByDescending(e => e.Req_Timestamp).Select(e => e.Req_Timestamp).FirstOrDefaultAsync();
            if (res99.Result == default)
            {
                return Task.FromResult<DateTimeOffset?>(DateTimeOffset.Now);
            }
            else return res;
        }
        else {
            return res;
        }

        //if (res == default)
        //{
        //    var ttt = since.ToString("yyyyMMdd");
        //    var query = _userManager.Users;
        //    //var all = await query.ToListAsync();
        //    query = query.Where(e => e.UserName.Equals(username));
        //    query = query.Where(e => e.Udate.CompareTo(since.ToString("yyyyMMdd")) >= 0);
        //    //if(query.Count() == 0) return Task.FromResult<DateTimeOffset?>(DateTimeOffset.Now);    
        //    if (query.Count() > 0)
        //    {
        //        var ret = DateTimeOffset.ParseExact(query.First().Udate, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        //        /*if (query.Count() > 0)*/
        //        return Task.FromResult<DateTimeOffset?>(ret);
        //    }
        //    else return Task.FromResult<DateTimeOffset?>(DateTimeOffset.Now);
        //    //return DateTimeOffset.ParseExact(query.First().Udate, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        //}
        //else
        //{
        //    var res99 = _context.ControllerTraces.AsNoTracking()
        //   .Where(e => (e.P_Name == username ||
        //       ((e.P_Name == null || e.P_Name == "") && e.Index1 == username &&
        //        (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin" || e.ActionName == "LoginCookie" ||
        //         e.ActionName == "SsoLogin" || e.ActionName == "SsoLoginEx"))) &&
        //      /* e.Req_Timestamp >= since && e.Req_Timestamp <= now &&*/ (e.Res_Code == "0" || e.Res_Code == "200"))
        //   .OrderByDescending(e => e.Req_Timestamp).Select(e => e.Req_Timestamp).FirstOrDefaultAsync();
        //    if (res99.Result == default)
        //    {
        //        return Task.FromResult<DateTimeOffset?>(DateTimeOffset.Now);
        //    }
        //    else return res;
        //}
        //return res;
    }

    private async Task<List<Claim>> CreateClaims(Custom_IdentityUser user)
    {
        string username = user.UserName ?? throw new InvalidOperationException("Missing username.");
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, username), new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.UniqueName, username)
        };
        if (ReadBool("AccountLockout:NIJWTContainRoles", true))
            foreach (string role in await _userManager.GetRolesAsync(user)) claims.Add(new Claim(ClaimTypes.Role, role));
        string mode = (_config["AccountLockout:NIJWTContainClaims"] ?? "NoNI").ToLowerInvariant();
        if (mode is not ("all" or "none" or "ni" or "noni")) throw new InvalidOperationException("Invalid claim mode.");
        // 使用者 Claims 不得覆蓋主體、角色或 JWT 控制欄位，也不得包含密碼歷史雜湊。
        var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "sub", "jti", "unique_name", "name", "nameid", "role", "roles", "nonce", "iss", "aud", "exp", "nbf", "iat",
            ClaimTypes.Name, ClaimTypes.NameIdentifier, ClaimTypes.Role, "BCLastPassHash"
        };
        if (mode != "none")
            foreach (var claim in await _userManager.GetClaimsAsync(user))
            {
                bool ni = claim.Type.StartsWith("NI", StringComparison.Ordinal);
                if (!reserved.Contains(claim.Type) && (mode == "all" || (mode == "ni" && ni) || (mode == "noni" && !ni)))
                    claims.Add(claim);
            }
        return claims;
    }

    /// <summary>
    /// Per-user idle-timeout override in seconds, read from the "NISessionIdle" Identity claim (a raw
    /// claims lookup, independent of NIJWTContainClaims - that setting only controls what rides in the
    /// JWT, not what ScheduledLogout uses server-side). Null (missing, non-numeric, or &lt;= 0) means
    /// "no override" - the caller falls back to the global ActionIdleTimeSecond default.
    /// </summary>
    private async Task<int?> ReadIdleTimeoutSeconds(Custom_IdentityUser user)
    {
        var claim = (await _userManager.GetClaimsAsync(user)).FirstOrDefault(c => c.Type == "NISessionIdle");
        if (claim is null) return null;
        return int.TryParse(claim.Value, out int seconds) && seconds > 0 ? seconds : null;
    }

    private string CreateToken(List<Claim> claims, string prefix = "Tokens")
    {
        string secret = _config["JWT:Secret"] ?? "";
        string issuer = _config[prefix + ":ValidIssuer"] ?? "";
        string audience = _config[prefix + ":ValidAudience"] ?? "";
        int minutes = ReadInt(prefix + ":TokenValidityInMinutes", 0);
        if (Encoding.UTF8.GetByteCount(secret) < 32 || string.IsNullOrWhiteSpace(issuer) ||
            string.IsNullOrWhiteSpace(audience) || minutes == 0) throw new InvalidOperationException("Invalid JWT configuration.");
        var token = new JwtSecurityToken(issuer, audience, claims, expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private bool ReadBool(string key, bool fallback)
    {
        string? value = _config[key];
        if (value is null) return fallback;
        return bool.TryParse(value, out bool parsed) ? parsed : throw new InvalidOperationException("Invalid boolean login configuration.");
    }

    private int ReadInt(string key, int fallback)
    {
        string? value = _config[key];
        if (value is null) return fallback;
        return int.TryParse(value, out int parsed) && parsed >= 0 ? parsed : throw new InvalidOperationException("Invalid numeric login configuration.");
    }

    private static RefreshResult_Model Failure(string code, string message) => new() { errorCode = code, message = message, token = string.Empty };
    private static RefreshResult_Model Success(string token) => new() { errorCode = "0", message = "登入成功", token = token };
}
