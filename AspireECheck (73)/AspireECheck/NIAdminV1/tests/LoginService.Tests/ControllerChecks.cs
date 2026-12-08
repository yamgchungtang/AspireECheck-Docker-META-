using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using NIAdminV1.Common;
using NIAdminV1.Controllers;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NIAdminV1.OutputModels;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

static class ControllerChecks
{
    public static async Task<int> Run(TestContext db, FakeUsers users, FakeSignIn signIn, TestConfig config, HttpContextAccessor accessor)
    {
        int count = 0;
        void Check(bool condition, string name) { if (!condition) throw new Exception(name); count++; Console.WriteLine("PASS " + name); }
        config.Values["AccountLockout:NIMaxIdleDaysAllowed"] = "0";
        config.Values["AccountLockout:NIDoubleLoginAllowed"] = "true";
        foreach (var prefix in new[] { "JWT", "JWTRefresh" })
        {
            config.Values[prefix + ":ValidIssuer"] = "REDACTED_CONFIGURE_LOCALLY";
            config.Values[prefix + ":ValidAudience"] = "REDACTED_CONFIGURE_LOCALLY";
            config.Values[prefix + ":TokenValidityInMinutes"] = "5";
        }
        config.Values["JWTRefresh:RefreshTokenValidityInDays"] = "1";
        config.Values["ActionIdleTimeSecond"] = "1800";
        await db.UserSessions.ExecuteDeleteAsync();
        await db.ControllerTraces.ExecuteDeleteAsync();
        db.ChangeTracker.Clear();
        users.Account = new() { Id = "alice-id", UserName = "alice", Uid = "alice", Uname = "Alice", RefreshTokenExpiryTime = DateTimeOffset.UtcNow };
        users.Database = db;
        db.Users.Add(users.Account);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        users.Claims = [];
        users.Roles = ["user"];
        accessor.HttpContext = null;
        var service = new LoginService(db, signIn, users, null!, accessor, config);
        using var host = await new HostBuilder().ConfigureWebHost(web => web.UseTestServer().ConfigureServices(services =>
        {
            services.AddSingleton<IHttpContextAccessor>(accessor);
            services.AddSingleton<Identity_DbContext>(db);
            services.AddSingleton<IYTBConfig>(config);
            services.AddSingleton<ILoginService>(service);
            services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.AddAntiforgery(o => o.HeaderName = "X-CSRF-TOKEN");
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
            {
                o.TokenValidationParameters = new()
                {
                    ValidIssuer = "REDACTED_CONFIGURE_LOCALLY", ValidAudience = "REDACTED_CONFIGURE_LOCALLY", ValidateIssuer = true, ValidateAudience = true,
                    ValidateLifetime = true, ClockSkew = TimeSpan.Zero, ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.Values["JWT:Secret"]))
                };
                o.Events = new JwtBearerEvents { OnMessageReceived = c =>
                {
                    if (!string.IsNullOrWhiteSpace(c.Request.Headers.Authorization)) c.HttpContext.Items["AuthTokenSource"] = "Header";
                    else if (c.Request.Cookies.TryGetValue("bc_access_token", out var token)) { c.Token = token; c.HttpContext.Items["AuthTokenSource"] = "Cookie"; }
                    return Task.CompletedTask;
                }};
            });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(LoginController).Assembly)
                .ConfigureApplicationPartManager(p => p.FeatureProviders.Add(new OnlyLogin()));
        }).Configure(app =>
        {
            app.UseRouting(); app.UseAuthentication(); app.UseMiddleware<JwtMiddleware>(); app.UseAuthorization();
            app.UseEndpoints(e => e.MapControllers());
        })).StartAsync();
        using var client = host.GetTestClient();
        client.BaseAddress = new Uri("https://localhost");
        string Token(string name, string role) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("REDACTED_CONFIGURE_LOCALLY", "REDACTED_CONFIGURE_LOCALLY",
            [new(JwtRegisteredClaimNames.UniqueName, name), new(ClaimTypes.Role, role)], expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.Values["JWT:Secret"])), SecurityAlgorithms.HmacSha256)));
        async Task<HttpResponseMessage> Send(HttpMethod method, string action, object? body = null, string? bearer = null, string? cookie = null, string? csrf = null)
        {
            using var request = new HttpRequestMessage(method, "/api/Login/" + action);
            if (body is not null) request.Content = JsonContent.Create(body);
            if (bearer is not null) request.Headers.Authorization = new("Bearer", bearer);
            if (cookie is not null) request.Headers.Add("Cookie", cookie);
            if (csrf is not null) request.Headers.Add("X-CSRF-TOKEN", csrf);
            return await client.SendAsync(request);
        }
        var input = new InputLoginDt { UserName = "alice", Password = "REDACTED_CONFIGURE_LOCALLY", Uid = "forged:ip" };
        Check((await Send(HttpMethod.Post, "LoginCheck")).StatusCode == HttpStatusCode.Unauthorized, "HTTP anonymous protected endpoint is 401");
        Check((await Send(HttpMethod.Get, "LastLogin?username=alice")).StatusCode == HttpStatusCode.Unauthorized, "HTTP LastLogin is no longer anonymous");
        Check((await Send(HttpMethod.Post, "RevokeAll", bearer: Token("alice", "user"))).StatusCode == HttpStatusCode.Forbidden, "HTTP ordinary user cannot revoke all");
        Check((await Send(HttpMethod.Post, "ClearAllUserSession", bearer: Token("alice", "user"))).StatusCode == HttpStatusCode.Forbidden, "HTTP ordinary user cannot clear all sessions");
        Check((await Send(HttpMethod.Post, "Revoke?username=bob", bearer: Token("alice", "user"))).StatusCode == HttpStatusCode.Forbidden, "HTTP user cannot revoke someone else");
        Check((await Send(HttpMethod.Get, "LastOKAction?username=bob", bearer: Token("alice", "user"))).StatusCode == HttpStatusCode.Forbidden, "HTTP user cannot read another user's activity");
        Check((await Send(HttpMethod.Get, "ScheduledLogout", bearer: Token("alice", "uu"))).StatusCode == HttpStatusCode.NotFound, "HTTP schedule is not exposed");
        Check((await Send(HttpMethod.Get, "LastOKActionInSeconds", bearer: Token("alice", "uu"))).StatusCode == HttpStatusCode.NotFound, "HTTP internal activity helper is not exposed");
        Check((await Send(HttpMethod.Get, "ClearAllUserSession", bearer: Token("alice", "uu"))).StatusCode == HttpStatusCode.MethodNotAllowed, "HTTP GET cannot mutate all sessions");
        Check((await Send(HttpMethod.Post, "LoginCheck", bearer: "malformed")).StatusCode == HttpStatusCode.Unauthorized, "Malformed JWT yields 401 rather than middleware exception");
        var basic = await Send(HttpMethod.Post, "Login", input);
        var basicResult = (await basic.Content.ReadFromJsonAsync<LoginResult_Model>())!;
        Check(basicResult.errorCode == "0" && !basic.Headers.Contains("Set-Cookie"), "HTTP Login delegates to service without writing auth cookie");
        users.TwoFactor = true;
        Check((await (await Send(HttpMethod.Post, "LoginEx", input)).Content.ReadFromJsonAsync<RefreshResult_Model>())!.errorCode == "1", "HTTP LoginEx cannot bypass two-factor");
        users.TwoFactor = false;
        signIn.Result = Microsoft.AspNetCore.Identity.SignInResult.LockedOut;
        Check((await (await Send(HttpMethod.Post, "LoginEx", input)).Content.ReadFromJsonAsync<RefreshResult_Model>())!.errorCode == "2", "HTTP LoginEx cannot bypass lockout");
        signIn.Result = Microsoft.AspNetCore.Identity.SignInResult.Success;
        var special = await Send(HttpMethod.Post, "SpecialLogin", new InputLoginDt.UserConfirmData { userID = "alice", group = "super" });
        Check((await special.Content.ReadFromJsonAsync<LoginResult_Model>())!.errorCode == "10" && await db.Users.CountAsync() == 1, "HTTP SpecialLogin refuses without deleting account");
        Check((await Send(HttpMethod.Post, "LoginCookie", input)).StatusCode == HttpStatusCode.Forbidden, "HTTP cookie login requires CSRF");
        Check((await Send(HttpMethod.Post, "LoginCookie", input, bearer: "fake")).StatusCode == HttpStatusCode.Forbidden, "Fake Bearer header cannot bypass cookie login CSRF");
        var csrfResponse = await Send(HttpMethod.Get, "CsrfToken");
        var csrfData = await csrfResponse.Content.ReadFromJsonAsync<JsonElement>();
        string csrf = csrfData.GetProperty("requestToken").GetString()!;
        string antiCookie = csrfResponse.Headers.GetValues("Set-Cookie").First().Split(';')[0];
        var cookieLogin = await Send(HttpMethod.Post, "LoginCookie", input, cookie: antiCookie, csrf: csrf);
        var cookieResult = (await cookieLogin.Content.ReadFromJsonAsync<LoginResult_Model>())!;
        string cookieHeader = cookieLogin.Headers.GetValues("Set-Cookie").Single(s => s.StartsWith("bc_access_token="));
        Check(cookieResult.errorCode == "0" && cookieHeader.Contains("httponly", StringComparison.OrdinalIgnoreCase) && cookieHeader.Contains("secure", StringComparison.OrdinalIgnoreCase), "HTTP valid CSRF cookie login succeeds with secure HttpOnly cookie");
        string expiryText = cookieHeader.Split(';').Single(p => p.TrimStart().StartsWith("expires=", StringComparison.OrdinalIgnoreCase)).Trim()[8..];
        Check(DateTimeOffset.Parse(expiryText).UtcDateTime == new JwtSecurityTokenHandler().ReadJwtToken(cookieResult.token).ValidTo, "Auth cookie expiration matches JWT expiration");
        string authCookie = cookieHeader.Split(';')[0];
        Check((await Send(HttpMethod.Post, "Logout", cookie: authCookie)).StatusCode == HttpStatusCode.Forbidden, "HTTP Cookie logout rejects missing CSRF");
        string bothCookies = authCookie + "; " + antiCookie;
        var signedCsrfResponse = await Send(HttpMethod.Get, "CsrfToken", cookie: bothCookies);
        var signedCsrf = await signedCsrfResponse.Content.ReadFromJsonAsync<JsonElement>();
        Check((await Send(HttpMethod.Post, "Logout", cookie: bothCookies, csrf: signedCsrf.GetProperty("requestToken").GetString())).StatusCode == HttpStatusCode.OK,
            "HTTP authenticated Cookie logout accepts refreshed CSRF token");
        await Send(HttpMethod.Post, "Login", input, bearer: Token("bob", "user"));
        var lastLoginTrace = await db.ControllerTraces.AsNoTracking().Where(t => t.ActionName == "Login")
            .OrderByDescending(t => t.ControllerTraceId).FirstAsync();
        Check(lastLoginTrace.Index1 == "alice" && lastLoginTrace.P_Name == null, "Login audit attributes target account independently of existing Bearer identity");
        var malformedRefresh = await Send(HttpMethod.Post, "RefreshToken", new TokenModel { AccessToken = "bad", RefreshToken = "bad" });
        Check((await malformedRefresh.Content.ReadFromJsonAsync<RefreshResult_Model>())!.errorCode == "2", "HTTP malformed refresh token returns controlled failure");
        users.Roles = ["user", "JWTRefresh"];
        var extended = (await (await Send(HttpMethod.Post, "LoginEx", input)).Content.ReadFromJsonAsync<RefreshResult_Model>())!;
        Check(extended.errorCode == "0" && extended.refreshToken != "", "HTTP LoginEx issues access and refresh credentials");
        var oldPair = new TokenModel { AccessToken = extended.token, RefreshToken = extended.refreshToken };
        foreach (var invalid in new[] { ("wrong-issuer", "REDACTED_CONFIGURE_LOCALLY"), ("REDACTED_CONFIGURE_LOCALLY", "wrong-audience") })
        {
            var decoded = new JwtSecurityTokenHandler().ReadJwtToken(extended.token);
            var wrongToken = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(invalid.Item1, invalid.Item2,
                decoded.Claims.Where(c => c.Type != "iss" && c.Type != "aud" && c.Type != "exp"), expires: DateTime.UtcNow.AddMinutes(5),
                signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.Values["JWT:Secret"])), SecurityAlgorithms.HmacSha256)));
            var rejected = await Send(HttpMethod.Post, "RefreshToken", new TokenModel { AccessToken = wrongToken, RefreshToken = extended.refreshToken });
            Check((await rejected.Content.ReadFromJsonAsync<RefreshResult_Model>())!.errorCode == "2", "HTTP refresh rejects " + invalid.Item1 + "/" + invalid.Item2);
        }
        var rotated = (await (await Send(HttpMethod.Post, "RefreshToken", oldPair)).Content.ReadFromJsonAsync<RefreshResult_Model>())!;
        Check(rotated.errorCode == "0" && rotated.refreshToken != extended.refreshToken, "HTTP refresh rotates credential");
        Check((await (await Send(HttpMethod.Post, "RefreshToken", oldPair)).Content.ReadFromJsonAsync<RefreshResult_Model>())!.errorCode == "2", "HTTP refresh replay rejected by conditional database update");
        // Refresh manager reads current database state; reset fake's snapshot after atomic update.
        users.Account = await db.Users.AsNoTracking().SingleAsync();
        users.Locked = true;
        var newPair = new TokenModel { AccessToken = rotated.token, RefreshToken = rotated.refreshToken };
        Check((await (await Send(HttpMethod.Post, "RefreshToken", newPair)).Content.ReadFromJsonAsync<RefreshResult_Model>())!.errorCode == "2", "HTTP refresh rejects newly locked account");
        users.Locked = false;
        Check((await Send(HttpMethod.Post, "SpecialLogout", bearer: Token("alice", "user"))).StatusCode == HttpStatusCode.OK && await db.Users.CountAsync() == 1, "HTTP SpecialLogout preserves account");
        Check((await (await Send(HttpMethod.Post, "RefreshToken", newPair)).Content.ReadFromJsonAsync<RefreshResult_Model>())!.errorCode == "2", "HTTP logout prevents refresh reuse");
        Check((await Send(HttpMethod.Post, "RevokeAll", bearer: Token("alice", "uu"))).StatusCode == HttpStatusCode.OK, "HTTP uu can revoke all");
        var traces = await db.ControllerTraces.AsNoTracking().ToListAsync();
        Check(traces.All(t => t.Index2 != basicResult.token && t.Index1 != extended.refreshToken && t.Req_RemoteIP != "forged"), "Audit excludes token values and untrusted client IP");
        Check(traces.Any(t => t.ActionName == "LoginEx" && t.Res_Code == "2"), "Audit records failed authentication as failure");
        return count;
    }
    sealed class OnlyLogin : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
        {
            foreach (var c in feature.Controllers.ToList()) if (c.AsType() != typeof(LoginController)) feature.Controllers.Remove(c);
        }
    }
}
