using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();
await using var db = new TestContext(connection);
await db.Database.EnsureCreatedAsync();
var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
var users = new FakeUsers();
var signIn = new FakeSignIn(users, http);
var config = new TestConfig();
var service = new LoginService(db, signIn, users, null!, http, config);
var credentials = new InputLoginDt { UserName = "alice", Password = "REDACTED_CONFIGURE_LOCALLY" };
int checks = 0;
void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; Console.WriteLine("PASS " + message); }

var special = await service.SpecialLogin(new() { userID = "alice", group = "super" });
Check(special.errorCode == "10" && special.token == "" && users.FindCalls == 0, "SpecialLogin refuses unverified data without account operations");
Check((await service.Login(null!)).errorCode != "0", "Null input is rejected");
users.Exists = false;
var missing = await service.Login(new() { UserName = "robert", Password = "REDACTED_CONFIGURE_LOCALLY" });
Check(missing.errorCode == "3" && missing.token == "", "Unknown privileged legacy name is rejected");
users.Exists = true;
signIn.Result = SignInResult.Failed;
Check((await service.Login(credentials)).errorCode == missing.errorCode, "Wrong password and unknown account share error code");
signIn.Result = SignInResult.LockedOut;
Check((await service.Login(credentials)).errorCode == "2", "Locked account receives no token");
signIn.Result = SignInResult.NotAllowed;
Check((await service.Login(credentials)).errorCode == "4", "Disallowed account receives no token");
signIn.Result = SignInResult.Success;
users.TwoFactor = true;
Check((await service.Login(credentials)).errorCode == "1", "Password alone cannot bypass two-factor");
users.TwoFactor = false;

var now = DateTimeOffset.UtcNow;
db.ControllerTraces.AddRange(
    new() { P_Name = null, Index1 = "bob", ActionName = "Login", Res_Code = "0", Req_Timestamp = now.AddMinutes(-1) },
    new() { P_Name = "alice", ActionName = "Query", Res_Code = "9", Req_Timestamp = now.AddMinutes(-2) },
    new() { P_Name = "alice", Res_Code = "0", Req_Timestamp = now.AddDays(1) });
await db.SaveChangesAsync();
Check(await service.LastOKActionInDays(30, "alice") is null, "Other users, failed actions and future timestamps do not count");
Check(await service.LastOKActionInDays(30, "admin") is null, "Admin has no implicit idle exemption");
config.Values["AccountLockout:NIMaxIdleDaysAllowed"] = "30";
Check((await service.Login(credentials)).errorCode == "6", "Inactive user rejected before Session creation");
var latest = now.AddMinutes(-3);
db.ControllerTraces.AddRange(
    new() { P_Name = null, Index1 = "alice", ActionName = "LoginCookie", Res_Code = "200", Req_Timestamp = latest },
    new() { P_Name = "alice", Res_Code = "0", Req_Timestamp = now.AddMinutes(-5) });
await db.SaveChangesAsync();
Check(await service.LastOKActionInDays(30, "alice") == latest, "Latest own successful action is returned without skipping first");
Check(await service.LastOKActionInSeconds(60, "alice") is null, "Seconds window excludes old own activity");

users.Claims = [new("sub", "bob"), new(ClaimTypes.Role, "super"), new("exp", "9999999999"), new("BCLastPassHash", "private"), new("NIBranch", "001"), new("department", "ops")];
var login = await service.Login(credentials);
Check(login.errorCode == "0" && login.token != "", "Valid credentials and recent activity issue JWT");
var token = new JwtSecurityTokenHandler().ReadJwtToken(login.token);
var validated = new JwtSecurityTokenHandler().ValidateToken(login.token, new TokenValidationParameters
{
    ValidateIssuer = true, ValidIssuer = "REDACTED_CONFIGURE_LOCALLY", ValidateAudience = true, ValidAudience = "REDACTED_CONFIGURE_LOCALLY",
    ValidateLifetime = true, ClockSkew = TimeSpan.Zero, ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.Values["JWT:Secret"]))
}, out _);
Check(validated.Identity?.IsAuthenticated == true, "JWT passes signature, issuer, audience and lifetime validation");
Check(token.Subject == "alice" && !token.Claims.Any(c => c.Value == "super" || c.Value == "private"), "User claims cannot overwrite subject, roles or leak password history");
Check(token.Claims.Any(c => c.Type == ClaimTypes.Role && c.Value == "user") && token.Claims.Any(c => c.Type == "NIBranch"), "Approved roles and business claims retained");
Check(!http.HttpContext.Response.Headers.ContainsKey("Set-Cookie") && signIn.SignOutCalls == 0, "JWT login has no cookie or logout side effect");
config.Values["AccountLockout:NIJWTContainClaims"] = "NI";
config.Values["AccountLockout:NIJWTContainRoles"] = "false";
token = new JwtSecurityTokenHandler().ReadJwtToken((await service.Login(credentials)).token);
Check(token.Claims.Any(c => c.Type == "NIBranch") && !token.Claims.Any(c => c.Type == "department" || c.Type == ClaimTypes.Role), "NI claim mode and roles setting enforced");
config.Values["AccountLockout:NIJWTContainClaims"] = "all";
config.Values["AccountLockout:NIJWTContainRoles"] = "true";
config.Values["AccountLockout:NIDoubleLoginAllowed"] = "invalid";
Check((await service.Login(credentials)).errorCode == "9", "Malformed policy fails closed");
config.Values["AccountLockout:NIDoubleLoginAllowed"] = "false";
config.Values["JWT:Secret"] = "short";
Check((await service.Login(credentials)).errorCode == "9" && !await db.UserSessions.AnyAsync(), "Bad JWT configuration leaves no session");
config.Values["JWT:Secret"] = new string('x', 32);
db.FailSessionSave = true;
Check((await service.Login(credentials)).errorCode == "9", "Session persistence failure returns no token");
Check(!db.ChangeTracker.Entries<UserSession>().Any() && !await db.UserSessions.AnyAsync(), "Failed session is rolled back and detached");
db.FailSessionSave = false;
login = await service.Login(credentials);
Check(login.errorCode == "0" && await db.UserSessions.CountAsync() == 1, "Single-login creates one session");
token = new JwtSecurityTokenHandler().ReadJwtToken(login.token);
Check(token.Claims.Single(c => c.Type == "nonce").Value == (await db.UserSessions.SingleAsync()).SessionId, "JWT nonce identifies committed session");
Check((await service.Login(credentials)).errorCode == "5" && await db.UserSessions.CountAsync() == 1, "Second login is rejected without extra session");
Check((await service.Logout()).errorCode == "4", "Anonymous logout rejected");
db.UserSessions.Add(new() { UserId = "bob-id", SessionId = "bob-session", LastActive = now });
await db.SaveChangesAsync();
http.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.Name, "alice")], "REDACTED_CONFIGURE_LOCALLY"));
config.Values["AccountLockout:NIDoubleLoginAllowed"] = "true";
Check((await service.Logout()).errorCode == "0", "Authenticated logout succeeds after policy change");
Check(await db.UserSessions.CountAsync() == 1 && (await db.UserSessions.SingleAsync()).UserId == "bob-id", "Logout removes only own sessions");
Check(signIn.SignOutCalls == 1 && http.HttpContext.Response.Headers.SetCookie.ToString().Contains("bc_access_token="), "Logout signs out and clears access cookie");
http.HttpContext = null;
Check(await service.LastOKActionInDays() is null && (await service.Logout()).errorCode == "4", "Missing HttpContext is handled");
checks += await ControllerChecks.Run(db, users, signIn, config, http);
checks += ChainedSignerChecks.Run();
Console.WriteLine($"All {checks} checks passed. No production database was used.");

sealed class TestContext(SqliteConnection connection) : Identity_DbContext
{
    public bool FailSessionSave { get; set; }
    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite(connection);
    protected override void OnModelCreating(ModelBuilder model)
    {
        foreach (var type in model.Model.GetEntityTypes().ToList()) model.Ignore(type.ClrType);
        model.Entity<Custom_IdentityUser>().HasKey(u => u.Id);
        model.Entity<Custom_IdentityUser>().Property(u => u.RefreshTokenExpiryTime).HasConversion(v => v.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero));
        model.Entity<UserSession>().HasKey(s => s.SessionId);
        model.Entity<UserSession>().Property(s => s.LastActive).HasConversion(v => v.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero));
        model.Entity<ControllerTrace>().HasKey(t => t.ControllerTraceId);
        model.Entity<ControllerTrace>().Ignore(t => t.Req_ParamList);
        model.Entity<ControllerTrace>().Property(t => t.Req_Timestamp).HasConversion(v => v!.Value.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero));
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (FailSessionSave && ChangeTracker.Entries<UserSession>().Any(e => e.State == EntityState.Added))
            throw new DbUpdateException("Synthetic persistence failure");
        return base.SaveChangesAsync(cancellationToken);
    }
}
sealed class FakeUsers() : UserManager<Custom_IdentityUser>(new NoWriteStore(), Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
    new PasswordHasher<Custom_IdentityUser>(), [], [], new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(),
    null!, NullLogger<UserManager<Custom_IdentityUser>>.Instance)
{
    public bool Exists = true, TwoFactor;
    public bool Locked;
    public Custom_IdentityUser? Account;
    public TestContext? Database;
    public List<string> Roles = ["user"];
    public int FindCalls;
    public List<Claim> Claims = [];
    public override bool SupportsUserTwoFactor => true;
    public override Task<Custom_IdentityUser?> FindByNameAsync(string name) { FindCalls++; return Task.FromResult<Custom_IdentityUser?>(Exists ? Account ?? new() { Id = "alice-id", UserName = name } : null); }
    public override async Task<IdentityResult> UpdateAsync(Custom_IdentityUser user)
    {
        if (Database is null) throw new Exception("Unexpected account update");
        Database.Update(user);
        await Database.SaveChangesAsync();
        Account = user;
        return IdentityResult.Success;
    }
    public override bool SupportsUserLockout => true;
    public override Task<bool> IsLockedOutAsync(Custom_IdentityUser user) => Task.FromResult(Locked);
    public override Task<bool> GetTwoFactorEnabledAsync(Custom_IdentityUser user) => Task.FromResult(TwoFactor);
    public override Task<IList<string>> GetRolesAsync(Custom_IdentityUser user) => Task.FromResult<IList<string>>(Roles);
    public override Task<IList<Claim>> GetClaimsAsync(Custom_IdentityUser user) => Task.FromResult<IList<Claim>>(Claims);
}
sealed class FakeSignIn(FakeUsers users, IHttpContextAccessor accessor) : SignInManager<Custom_IdentityUser>(users, accessor,
    new UserClaimsPrincipalFactory<Custom_IdentityUser>(users, Microsoft.Extensions.Options.Options.Create(new IdentityOptions())), Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
    NullLogger<SignInManager<Custom_IdentityUser>>.Instance, new AuthenticationSchemeProvider(Microsoft.Extensions.Options.Options.Create(new AuthenticationOptions())), new DefaultUserConfirmation<Custom_IdentityUser>())
{
    public SignInResult Result = SignInResult.Success;
    public int SignOutCalls;
    public override Task<bool> CanSignInAsync(Custom_IdentityUser user) => Task.FromResult(Result != SignInResult.NotAllowed);
    public override Task<SignInResult> CheckPasswordSignInAsync(Custom_IdentityUser user, string password, bool lockoutOnFailure) => Task.FromResult(Result);
    public override Task SignOutAsync() { SignOutCalls++; return Task.CompletedTask; }
}
sealed class NoWriteStore : IUserStore<Custom_IdentityUser>
{
    public void Dispose() { }
    public Task<IdentityResult> CreateAsync(Custom_IdentityUser u, CancellationToken c) => throw new Exception("Unexpected account creation");
    public Task<IdentityResult> UpdateAsync(Custom_IdentityUser u, CancellationToken c) => throw new Exception("Unexpected account update");
    public Task<IdentityResult> DeleteAsync(Custom_IdentityUser u, CancellationToken c) => throw new Exception("Unexpected account deletion");
    public Task<Custom_IdentityUser?> FindByIdAsync(string id, CancellationToken c) => throw new NotSupportedException();
    public Task<Custom_IdentityUser?> FindByNameAsync(string name, CancellationToken c) => throw new NotSupportedException();
    public Task<string> GetUserIdAsync(Custom_IdentityUser u, CancellationToken c) => Task.FromResult(u.Id);
    public Task<string?> GetUserNameAsync(Custom_IdentityUser u, CancellationToken c) => Task.FromResult(u.UserName);
    public Task<string?> GetNormalizedUserNameAsync(Custom_IdentityUser u, CancellationToken c) => Task.FromResult(u.NormalizedUserName);
    public Task SetUserNameAsync(Custom_IdentityUser u, string? name, CancellationToken c) => throw new NotSupportedException();
    public Task SetNormalizedUserNameAsync(Custom_IdentityUser u, string? name, CancellationToken c) => throw new NotSupportedException();
}
sealed class TestConfig : IYTBConfig
{
    public Dictionary<string, string> Values = new()
    {
        ["AccountLockout:NIMaxIdleDaysAllowed"] = "0", ["AccountLockout:NIJWTContainClaims"] = "all",
        ["JWT:Secret"] = new string('x', 32), ["Tokens:ValidIssuer"] = "REDACTED_CONFIGURE_LOCALLY", ["Tokens:ValidAudience"] = "REDACTED_CONFIGURE_LOCALLY",
        ["Tokens:TokenValidityInMinutes"] = "5"
    };
    public string this[string key] => Values.GetValueOrDefault(key)!;
    public string Get(string key) => this[key];
    public IConfigurationSection GetSection(string key) => throw new NotSupportedException();
    public string GetConnectionStringYTB(string key) => throw new Exception("Production connection forbidden");
    public string GetConnectionString(string key) => throw new Exception("Production connection forbidden");
    public string GetFTPPass() => throw new NotSupportedException();
    public string GetFPXCode() => throw new NotSupportedException();
}

