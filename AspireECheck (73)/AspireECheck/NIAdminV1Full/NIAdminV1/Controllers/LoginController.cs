using Microsoft.AspNetCore.Antiforgery;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.JsonPatch.Internal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.CodeAnalysis.Elfie.Model.Strings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection; //20250203_博士
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json.Linq;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NIAdminV1.OutputModels;
using NLog;
using NuGet.Common;
using StackExchange.Redis;
using System;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text;
using static NIAdminV1.InputModels.InputLoginDt;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIAdminV1.Controllers
{
    //[Route("/[controller]/[action]")]
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    public class LoginController : NIController
    {
        #region initial
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        //----------
        private readonly Identity_DbContext _context;
        private readonly /*IConfiguration*/IYTBConfig _config;
        //----------
        private readonly SignInManager<Custom_IdentityUser> _signInManager;
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        //----------
        IHttpContextAccessor _accessor; //20250203_博士
        private readonly IServiceProvider _serviceProvider; //20250203_博士
        //----------
        private string remoteIP = "";
        //---------- Cookie
        private const string AccessTokenCookieName = "bc_access_token";
        private const int AccessTokenCookieExpireMinutes = 480;
        //----------
        private readonly IAntiforgery _antiforgery;

        public LoginController(Identity_DbContext context,
            SignInManager<Custom_IdentityUser> signInManager,
            UserManager<Custom_IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IHttpContextAccessor accessor, //20250203_博士
            IServiceProvider serviceProvider, //20250203_博士
            /*IConfiguration */IYTBConfig config,
            IAntiforgery antiforgery)
        {
            _context = context;
            _config = config;
            //----------
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            //----------
            _accessor = accessor; //20250203_博士
            _serviceProvider = serviceProvider; //20250203_博士
            _antiforgery = antiforgery;
        }
        #endregion initial

        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 登入帳號 外部認證服務的特殊登入。
        /// </summary>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<LoginResult_Model> SpecialLogin([FromBody] UserConfirmData userData)
        {
            LoginResult_Model result = new();

            remoteIP = userData.IP;

            string strErrorCheck = UseEBag.Decrypt(userData.strError_Message, "REDACTED_CONFIGURE_LOCALLY");
            if (strErrorCheck != userData.userID)
            {
                result.errorCode = "10";
                result.message = "保護檢查失敗";
                return result;
            }

            var userExit = await _userManager.FindByNameAsync(userData.userID);
            if (userExit != null)
            {
                await _userManager.DeleteAsync(userExit);
            }

            await IdentitOneShot(userData);

            InputLoginDt login = new()
            {
                UserName = userData.userID,
                Uid = remoteIP,
                Password = "REDACTED_CONFIGURE_LOCALLY"
            };

            var r = await Login(login);
            return r.Value!;
        }

        private async Task IdentitOneShot(UserConfirmData userData)
        {
            Custom_IdentityUser NewUser = new()
            {
                UserName = userData.userID,
                Uid = userData.userID,
                Uname = userData.userName,
                Companycode = userData.branchID,
                Ugroup = userData.group
            };

            string Password = "REDACTED_CONFIGURE_LOCALLY";
            await _userManager.CreateAsync(NewUser, Password);
            Custom_IdentityUser user = await _userManager.FindByNameAsync(NewUser.UserName);

            bool userRoleExists = await _roleManager.RoleExistsAsync(userData.group);
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole
                {
                    Name = userData.group,
                    NormalizedName = userData.group
                });
            }

            await _userManager.AddToRoleAsync(user, userData.group);

            await _userManager.RemovePasswordAsync(user);
            await _userManager.AddPasswordAsync(user, Password);
            _logger.Info("200 : IdentityInitial");
        }

        /// <summary>
        /// 登出帳號 目前無使用
        /// </summary>
        [HttpPost]
        [Trace]
        [Authorize]
        public async Task<Result_Model> SpecialLogout()
        {
            Result_Model result = new();

            ClaimsPrincipal cp = HttpContext.User;
            var username = cp.Identity?.Name;

            var userExit = await _userManager.FindByNameAsync(username);
            if (userExit != null)
            {
                await _userManager.DeleteAsync(userExit);
            }

            string s = HttpContext.Request.Headers.Authorization.ToString();
            s.SkipWhile(e => e != ' ').Skip(1);
            _trace.Index2 = s;

            ClearAccessTokenCookie(); // ✅
            await _signInManager.SignOutAsync();

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 登入帳號 , 用戶數據沒有改變。
        /// 使用UserName Password
        /// </summary>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        //[ValidateAntiForgeryToken]
        [IgnoreAntiforgeryToken]
        public async Task<ActionResult<LoginResult_Model>> Login(InputLoginDt login)
        {
            MySetting mySetting = new();
            LoginResult_Model result = new();

            //var source = HttpContext.Items["AuthTokenSource"]?.ToString() ?? "Unknown";
            // source: Header / Cookie / None / Unknown

            //var XCSRFTOKEN = HttpContext.Request.Headers["X-CSRF-TOKEN"];

            //var source = HttpContext.Items["AuthTokenSource"]?.ToString() ?? "Unknown";

            //// 只在 Cookie 身分驗證時驗 CSRF
            //if (string.Equals(source, "Cookie", StringComparison.OrdinalIgnoreCase))
            //{
            //    try
            //    {
            //        await _antiforgery.ValidateRequestAsync(HttpContext);
            //    }
            //    catch (AntiforgeryValidationException)
            //    {
            //        return StatusCode(403, "Invalid CSRF token.");
            //    }
            //}

            //var hasBearer = HttpContext.Request.Headers.Authorization.ToString()
            //.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);

            //// 瀏覽器/非 Bearer 流程就驗 CSRF
            //if (!hasBearer)
            //{
            //    try
            //    {
            //        await _antiforgery.ValidateRequestAsync(HttpContext);
            //    }
            //    catch (AntiforgeryValidationException)
            //    {
            //        return StatusCode(403, "Invalid CSRF token.");
            //    }
            //}


            _trace.Index1 = login.UserName;
            if (!string.IsNullOrEmpty(login.Uid)) remoteIP = login.Uid;
            //var items = login.Uid?.Split(":") ?? new[] { "", "0" };


            string left="";
            string right="";
            string uid = login.Uid; // e.g. "domain:user:name"
            int lastColon = uid.LastIndexOf(':');

            if (lastColon >= 0)
            {
                left = uid[..lastColon];        // "domain:user"
                right = uid[(lastColon + 1)..];  // "name"
            }
            else
            {
                // 沒有 : 的處理
                left = uid;
                right = string.Empty;
            }
            _trace.Req_RemoteIP = left.Length > 50 ? left[..50] : left;

            _trace.Req_RemotePort = right.Length > 25 ? right[..25] : right; 


            //_trace.Req_RemoteIP = items[0];
            //_trace.Req_RemotePort = (items.Length == 2) ? items[1] : "0";

            string ipPath = "";
            var remote = HttpContext.Connection.RemoteIpAddress;
            if (remote != null)
            {
                var forwardedHeaders = HttpContext.Request.Headers["X-Forwarded-For"];
                for (int i = 0; i < forwardedHeaders.Count; i++)
                {
                    ipPath += IPAddress.Parse(forwardedHeaders[0]);
                    if (i < forwardedHeaders.Count - 1) ipPath += ":";
                }
            }

            if (ipPath != "") Add("XForwardPath", ipPath);

            try
            {
               
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(login.UserName + "");
                if (user != null)
                {
                    await _signInManager.SignOutAsync();
                    SignInResult passwordCheck = await _signInManager.PasswordSignInAsync(user, login.Password, false, true);

                    if (passwordCheck.Succeeded)
                    {
                        List<Claim> claims = new()
                        {
                            new Claim(JwtRegisteredClaimNames.Sub, user.UserName + ""),
                            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName + ""),
                            new Claim(JwtRegisteredClaimNames.Aud, remoteIP)
                        };

                        var roles = await _userManager.GetRolesAsync(user);
                        if (!roles.Contains("uu") && !roles.Contains("super"))
                        {
                            if (login.UserName?.ToLower() == /*"robert"*/"admin")
                            {
                                await IdentityInitial();
                            }
                        }

                        string roles_string = "";
                        var v3 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainRoles").Value;
                        if (v3 == "true" || v3 == null)
                        {
                            foreach (string role in roles)
                            {
                                claims.Add(new Claim(ClaimTypes.Role, role));
                                roles_string += role + ",";
                            }
                        }

                        var user_claims = await _userManager.GetClaimsAsync(user);
                        foreach (Claim claim in user_claims)
                        {
                            var v2 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainClaims").Value;
                            if (v2 == "all")
                            {
                                claims.Add(claim);
                            }
                            else if (v2 == "none")
                            {
                            }
                            else if (v2 == "NI")
                            {
                                if (claim.Type.StartsWith("NI")) claims.Add(claim);
                            }
                            else
                            {
                                if (!claim.Type.StartsWith("NI")) claims.Add(claim);
                            }
                        }

                        if (roles_string.Length > 0) roles_string = roles_string.Substring(0, roles_string.Length - 1);

                        var v1 = mySetting.MapAccountLockout?.First(e => e.Key == "NIDoubleLoginAllowed").Value;
                        if (v1 == "false")
                        {
                            var userSessionList = await _context.UserSessions.Where(e => e.UserId == user.Id).ToListAsync();
                            var sessionId = Guid.NewGuid().ToString();

                            if (userSessionList.Count <= 0)
                            {
                                var userSession = new UserSession
                                {
                                    SessionId = sessionId,
                                    UserId = user.Id,
                                    LastActive = DateTimeOffset.Now
                                };

                                _context.UserSessions.Add(userSession);
                                await _context.SaveChangesAsync();

                                claims.Add(new Claim(JwtRegisteredClaimNames.Nonce, sessionId));
                                _trace.Req_ContentType = sessionId;
                            }
                            else
                            {
                                result.errorCode = "5";
                                result.message = "重複登入";
                                throw new Exception();
                            }
                        }

                        bool br = false;
                        if (br == true)
                        {
                            result.errorCode = "5";
                            result.message = "重複登入";
                            throw new Exception();
                        }
                        else
                        {
                            JwtSecurityToken token = CreateToken(claims, "Tokens");

                            result.errorCode = "0";
                            result.message = "登入成功";

                            var v = mySetting.MapAccountLockout?.First(e => e.Key == "NIMaxIdleDaysAllowed").Value;
                            if (v != "0")
                            {
                                DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), login.UserName);
                                if (dt == null)
                                {
                                    result.errorCode = "6";
                                    result.message = $"沒有使用帳號的日期太久了, 超過{v}天";
                                    throw new Exception();
                                }
                            }

                            result.token = new JwtSecurityTokenHandler().WriteToken(token); // ✅ 保留回傳給 sessionStorage 客戶端
                            SetAccessTokenCookie(result.token); // ✅ 同步寫 Cookie 給 cookie 客戶端
                        }
                    }
                    else if (passwordCheck.RequiresTwoFactor)
                    {
                        result.errorCode = "1";
                        result.message = "需要雙重密碼";
                        throw new Exception();
                    }
                    else if (passwordCheck.IsLockedOut)
                    {
                        result.errorCode = "2";
                        result.message = "帳號已被鎖住";
                        throw new Exception();
                    }
                    else
                    {
                        if (login.UserName?.ToLower() == "robert")
                        {
                            await IdentityInitial();
                        }

                        result.errorCode = "3";
                        result.message = "密碼錯誤";
                        throw new Exception();
                    }
                }
                else
                {
                    if (login.UserName?.ToLower() == /*"robert"*/"admin")
                    {
                        await IdentityInitial();
                    }
                    else
                    {
                        result.errorCode = "4";
                        result.message = "帳號錯誤";
                        throw new Exception();
                    }
                }
            }
            catch
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯，請通知管理員";
                }
            }

            if (result.errorCode != "0")
            {
                ClearAccessTokenCookie(); // ✅ 失敗時避免殘留舊 cookie
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result != null ? Ok(result) : StatusCode(500, "Unexpected null result.");
        }

        /// <summary>
        /// 登入帳號 , 用戶數據沒有改變, using cookie。
        /// 使用UserName Password
        /// </summary>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        public async Task<ActionResult<LoginResult_Model>> LoginCookie(InputLoginDt login)
        {
            MySetting mySetting = new();
            LoginResult_Model result = new();

            //var source = HttpContext.Items["AuthTokenSource"]?.ToString() ?? "Unknown";
            // source: Header / Cookie / None / Unknown

            //var XCSRFTOKEN = HttpContext.Request.Headers["X-CSRF-TOKEN"];

            //var source = HttpContext.Items["AuthTokenSource"]?.ToString() ?? "Unknown";

            //// 只在 Cookie 身分驗證時驗 CSRF
            //if (string.Equals(source, "Cookie", StringComparison.OrdinalIgnoreCase))
            //{
            //    try
            //    {
            //        await _antiforgery.ValidateRequestAsync(HttpContext);
            //    }
            //    catch (AntiforgeryValidationException)
            //    {
            //        return StatusCode(403, "Invalid CSRF token.");
            //    }
            //}

            var hasBearer = HttpContext.Request.Headers.Authorization.ToString()
            .StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);

            // 瀏覽器/非 Bearer 流程就驗 CSRF
            if (!hasBearer)
            {
                try
                {
                    await _antiforgery.ValidateRequestAsync(HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    return StatusCode(403, "Invalid CSRF token.");
                }
            }


            _trace.Index1 = login.UserName;
            if (!string.IsNullOrEmpty(login.Uid)) remoteIP = login.Uid;
            var items = login.Uid?.Split(":") ?? new[] { "", "0" };
            _trace.Req_RemoteIP = items[0];
            _trace.Req_RemotePort = (items.Length == 2) ? items[1] : "0";

            string ipPath = "";
            var remote = HttpContext.Connection.RemoteIpAddress;
            if (remote != null)
            {
                var forwardedHeaders = HttpContext.Request.Headers["X-Forwarded-For"];
                for (int i = 0; i < forwardedHeaders.Count; i++)
                {
                    ipPath += IPAddress.Parse(forwardedHeaders[0]);
                    if (i < forwardedHeaders.Count - 1) ipPath += ":";
                }
            }

            if (ipPath != "") Add("XForwardPath", ipPath);

            try
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(login.UserName + "");
                if (user != null)
                {
                    await _signInManager.SignOutAsync();
                    SignInResult passwordCheck = await _signInManager.PasswordSignInAsync(user, login.Password, false, true);

                    if (passwordCheck.Succeeded)
                    {
                        List<Claim> claims = new()
                        {
                            new Claim(JwtRegisteredClaimNames.Sub, user.UserName + ""),
                            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName + ""),
                            new Claim(JwtRegisteredClaimNames.Aud, remoteIP)
                        };

                        var roles = await _userManager.GetRolesAsync(user);
                        if (!roles.Contains("uu") && !roles.Contains("super"))
                        {
                            if (login.UserName?.ToLower() == "robert")
                            {
                                await IdentityInitial();
                            }
                        }

                        string roles_string = "";
                        var v3 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainRoles").Value;
                        if (v3 == "true" || v3 == null)
                        {
                            foreach (string role in roles)
                            {
                                claims.Add(new Claim(ClaimTypes.Role, role));
                                roles_string += role + ",";
                            }
                        }

                        var user_claims = await _userManager.GetClaimsAsync(user);
                        foreach (Claim claim in user_claims)
                        {
                            var v2 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainClaims").Value;
                            if (v2 == "all")
                            {
                                claims.Add(claim);
                            }
                            else if (v2 == "none")
                            {
                            }
                            else if (v2 == "NI")
                            {
                                if (claim.Type.StartsWith("NI")) claims.Add(claim);
                            }
                            else
                            {
                                if (!claim.Type.StartsWith("NI")) claims.Add(claim);
                            }
                        }

                        if (roles_string.Length > 0) roles_string = roles_string.Substring(0, roles_string.Length - 1);

                        var v1 = mySetting.MapAccountLockout?.First(e => e.Key == "NIDoubleLoginAllowed").Value;
                        if (v1 == "false")
                        {
                            var userSessionList = await _context.UserSessions.Where(e => e.UserId == user.Id).ToListAsync();
                            var sessionId = Guid.NewGuid().ToString();

                            if (userSessionList.Count <= 0)
                            {
                                var userSession = new UserSession
                                {
                                    SessionId = sessionId,
                                    UserId = user.Id,
                                    LastActive = DateTimeOffset.Now
                                };

                                _context.UserSessions.Add(userSession);
                                await _context.SaveChangesAsync();

                                claims.Add(new Claim(JwtRegisteredClaimNames.Nonce, sessionId));
                                _trace.Req_ContentType = sessionId;
                            }
                            else
                            {
                                result.errorCode = "5";
                                result.message = "重複登入";
                                throw new Exception();
                            }
                        }

                        bool br = false;
                        if (br == true)
                        {
                            result.errorCode = "5";
                            result.message = "重複登入";
                            throw new Exception();
                        }
                        else
                        {
                            JwtSecurityToken token = CreateToken(claims, "Tokens");

                            result.errorCode = "0";
                            result.message = "登入成功";

                            var v = mySetting.MapAccountLockout?.First(e => e.Key == "NIMaxIdleDaysAllowed").Value;
                            if (v != "0")
                            {
                                DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), login.UserName);
                                if (dt == null)
                                {
                                    result.errorCode = "6";
                                    result.message = $"沒有使用帳號的日期太久了, 超過{v}天";
                                    throw new Exception();
                                }
                            }

                            result.token = new JwtSecurityTokenHandler().WriteToken(token); // ✅ 保留回傳給 sessionStorage 客戶端
                            SetAccessTokenCookie(result.token); // ✅ 同步寫 Cookie 給 cookie 客戶端
                        }
                    }
                    else if (passwordCheck.RequiresTwoFactor)
                    {
                        result.errorCode = "1";
                        result.message = "需要雙重密碼";
                        throw new Exception();
                    }
                    else if (passwordCheck.IsLockedOut)
                    {
                        result.errorCode = "2";
                        result.message = "帳號已被鎖住";
                        throw new Exception();
                    }
                    else
                    {
                        if (login.UserName?.ToLower() == "robert")
                        {
                            await IdentityInitial();
                        }

                        result.errorCode = "3";
                        result.message = "密碼錯誤";
                        throw new Exception();
                    }
                }
                else
                {
                    if (login.UserName?.ToLower() == "robert")
                    {
                        await IdentityInitial();
                    }
                    else
                    {
                        result.errorCode = "4";
                        result.message = "帳號錯誤";
                        throw new Exception();
                    }
                }
            }
            catch
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯，請通知管理員";
                }
            }

            if (result.errorCode != "0")
            {
                ClearAccessTokenCookie(); // ✅ 失敗時避免殘留舊 cookie
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result != null ? Ok(result) : StatusCode(500, "Unexpected null result.");
        }

        private async Task<List<string>> GetUserClaimValues(string username, string type)
        {
            List<string> retList = new();
            var claims = User?.Claims;

            if (username != "")
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(username);
                if (user != null)
                {
                    claims = _userManager.GetClaimsAsync(user).Result;
                    if (!string.IsNullOrEmpty(type))
                    {
                        claims = claims.Where(e => e.Value == type).ToList();
                    }
                }
            }

            foreach (Claim claim in claims)
            {
                retList.Append(claim.Value);
            }
            return retList;
        }

#pragma warning disable API1000 // Action returns undeclared status code
        /// <summary>
        /// 登出帳號 目前無使用
        /// </summary>
        [HttpPost]
        [Trace]
        [Authorize]
        public async Task<Result_Model> Logout()
        {
            MySetting mySetting = new();
            Result_Model result = new();

            string s = HttpContext.Request.Headers.Authorization.ToString();
            s.SkipWhile(e => e != ' ').Skip(1);

            var v1 = mySetting.MapAccountLockout?.First(e => e.Key == "NIDoubleLoginAllowed").Value;
            if (v1 == "false")
            {
                ClaimsPrincipal cp = HttpContext.User;
                string? currentUerName = cp.Identity?.Name;

                if (!string.IsNullOrEmpty(currentUerName))
                {
                    var user = await _userManager.FindByNameAsync(currentUerName);
                    var id = user.Id;

                    try
                    {
                        var userSession = await _context.UserSessions.FirstOrDefaultAsync(u => u.UserId == id);
                        if (userSession != null)
                        {
                            _context.UserSessions.Remove(userSession);
                            await _context.SaveChangesAsync();
                            _trace.Req_ContentType = userSession.SessionId;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            ClearAccessTokenCookie(); // ✅
            await _signInManager.SignOutAsync();

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }


        /// <summary>
        /// 程式會規劃每 30 秒呼叫一次，以檢查是否有使用者工作階段空閒時間過長，如果有，則刪除會話並登出使用者。
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Scheduled("0/30 * * * * ?")] // Every 30 seconds
        public async Task<Result_Model> ScheduledLogout()
        {
            try
            {
                string actionIdleTimeSecond = _config["ActionIdleTimeSecond"];

                using (var scope = _serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
                    var list = await context.UserSessions.ToListAsync();
                    foreach (var session in list)
                    {
                        var user = await context.Users.FindAsync(session.UserId);
                        string? UserName = user.UserName;
                        var tLast = await LastOKActionInSeconds(context, int.Parse(actionIdleTimeSecond), UserName);
                        if (tLast == null)
                        {
                            context.UserSessions.Remove(session);
                            await context.SaveChangesAsync();

                            ControllerTrace _trace = new()
                            {
                                ControllerName = "Login",
                                ActionName = "Logout",
                                RouteName = "via schedule",
                                P_Name = user.UserName,
                                P_IsAuthenticated = false,
                                Index1 = "",
                                Index2 = "",
                                Req_Path = "",
                                Req_Query = "",
                                Req_Protocal = "",
                                Req_Timestamp = DateTime.Now,
                                Req_LocalIP = "",
                                Req_LocalPort = "",
                                Req_RemoteIP = "",
                                Req_RemotePort = "",
                                Req_Method = "",
                                Req_Scheme = "",
                                Req_ContentType = session.SessionId,
                                Res_Code = "0",
                                Res_Note = ""
                            };
                            context.ControllerTraces.Add(_trace);
                            await context.SaveChangesAsync();
                        }
                    }
                }

                return new Result_Model();
            }
            catch
            {
                return new Result_Model();
            }
        }
        /// <summary>
        /// 從資料庫中清除所有使用者會話。
        /// </summary>
        /// <remarks>此端點會依序處理所有會話。如果刪除會話失敗，
        /// 錯誤訊息將累積在結果訊息中，同時繼續處理剩餘的
        /// 會話。</remarks>
        /// <returns>A <see cref="Result_Model"/> containing the operation status and error details for any sessions that failed
        /// to be removed.</returns>
        [HttpGet]
        public async Task<Result_Model> ClearAllUserSession()
        {
            Result_Model result = new();
            var list = await _context.UserSessions.ToListAsync();
            foreach (var session in list)
            {
                try
                {
                    var user = await _context.Users.FindAsync(session.UserId);
                    _context.UserSessions.Remove(session);
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    result.errorCode = "1";
                    result.message += session.SessionId + " UserId= " + session.UserId + " ,";
                }
            }
            return result;
        }


        /// <summary>
        /// 從資料庫中刪除指定使用者的所有活動會話。
        /// </summary>
        /// <param name="userName">若要清除其會話的使用者的使用者名稱。 </param>
        /// <returns>A result object containing error codes and messages for any sessions that failed to be removed.</returns>
        [HttpGet]
        public async Task<Result_Model> ClearAUserSession(string userName)
        {
            Result_Model result = new();
            var list = await _context.UserSessions.ToListAsync();
            foreach (var session in list)
            {
                try
                {
                    var user = await _context.Users.FirstOrDefaultAsync(e => e.UserName == userName);
                    if (user.Id == session.UserId)
                    {
                        _context.UserSessions.Remove(session);
                        await _context.SaveChangesAsync();
                    }
                }
                catch
                {
                    result.errorCode = "1";
                    result.message += session.SessionId + " UserId= " + session.UserId + " ,";
                }
            }
            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public LoginResult_Model LoginCheck()
        {
            return new LoginResult_Model();
        }

        private async Task IdentityInitial()
        {
            Custom_IdentityUser NewUser = new()
            {
                UserName = "robert",
                Uid = "robert",
                Uname = "robert"
            };
            string Password = "REDACTED_CONFIGURE_LOCALLY";

            await _userManager.CreateAsync(NewUser, Password);
            Custom_IdentityUser user = await _userManager.FindByNameAsync(NewUser.UserName);

            bool userRoleExists = await _roleManager.RoleExistsAsync("user");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole { Name = "user", NormalizedName = "user" });
            }

            userRoleExists = await _roleManager.RoleExistsAsync("uu");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole { Name = "uu", NormalizedName = "uu" });
            }

            userRoleExists = await _roleManager.RoleExistsAsync("super");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole { Name = "super", NormalizedName = "super" });
            }

            userRoleExists = await _roleManager.RoleExistsAsync("JWTRefresh");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole { Name = "JWTRefresh", NormalizedName = "JWTRefresh" });
            }

            await _userManager.AddToRoleAsync(user, "user");
            await _userManager.AddToRoleAsync(user, "uu");
            await _userManager.AddToRoleAsync(user, "super");
            await _userManager.AddToRoleAsync(user, "JWTRefresh");

            await _userManager.RemovePasswordAsync(user);
            await _userManager.AddPasswordAsync(user, Password);
            _logger.Info("200 : IdentityInitial");
        }

        #region refresh token
        /// <summary>
        /// 使用憑證驗證使用者身份，並產生 JWT 存取權杖和刷新令牌（可選會話管理和安全性策略執行）。
        /// </summary>
        /// <remarks>執行安全性驗證，包括密碼驗證、空閒帳戶偵測、重複登入預防以及基於角色/聲明的 JWT 自訂。登入成功後設定身份驗證 cookie。.</remarks>
        /// <param name="model">Login credentials containing username and password.</param>
        /// <returns>Authentication result containing generated tokens, expiration information, error code, and status message.</returns>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDt model)
        {
            RefreshResult_Model result = new();
            MySetting mySetting = new();

            string left = "";
            string right = "";
            string uid = model.Uid; // e.g. "domain:user:name"
            int lastColon = uid.LastIndexOf(':');

            if (lastColon >= 0)
            {
                left = uid[..lastColon];        // "domain:user"
                right = uid[(lastColon + 1)..];  // "name"
            }
            else
            {
                // 沒有 : 的處理
                left = uid;
                right = string.Empty;
            }
            _trace.Req_RemoteIP = left.Length > 50 ? left[..50] : left;
            _trace.Req_RemotePort = right.Length > 25 ? right[..25] : right ;

            string ipPath = "";
            var remote = HttpContext.Connection.RemoteIpAddress;
            if (remote != null)
            {
                var forwardedHeaders = HttpContext.Request.Headers["X-Forwarded-For"];
                for (int i = 0; i < forwardedHeaders.Count; i++)
                {
                    ipPath += IPAddress.Parse(forwardedHeaders[0]);
                    if (i < forwardedHeaders.Count - 1) ipPath += ":";
                }
            }

            if (ipPath != "") Add("XForwardPath", ipPath);

            try
            {
                _trace.Index1 = model.UserName;
                if (!string.IsNullOrEmpty(model.Uid)) remoteIP = model.Uid;
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(model.UserName);
                

                if (user == null)
                {
                    if (model.UserName?.ToLower() == /*"robert"*/"admin")
                    {
                        await IdentityInitial();
                        user = await _userManager.FindByNameAsync(model.UserName);
                    }
                    else
                    {
                        result.errorCode = "10";
                        result.message = "帳號不存在";
                        throw new Exception();
                    }
                }

                if (user != null && await _userManager.CheckPasswordAsync(user, model.Password))
                {
                    var v = mySetting.MapAccountLockout?.First(e => e.Key == "NIMaxIdleDaysAllowed").Value;
                    if (v != "0")
                    {
                        DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), model.UserName);
                        if (model.UserName != "admin" && dt == null)
                        {
                            result.errorCode = "6";
                            result.message = $"沒有使用帳號的日期太久了, 超過{v}天";
                            throw new Exception();
                        }
                    }

                    var userRoles = await _userManager.GetRolesAsync(user);
                    var authClaims = new List<Claim>
                    {
                         new Claim(JwtRegisteredClaimNames.Sub, user.UserName + ""),
                         new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                         new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName + ""),
                         new Claim(JwtRegisteredClaimNames.Aud, remoteIP)
                    };
                    var roles = await _userManager.GetRolesAsync(user);
                    if (!roles.Contains("uu") && !roles.Contains("super"))
                    {
                        if (model.UserName?.ToLower() == /*"robert"*/"admin")
                        {
                            await IdentityInitial();
                        }
                    }


                    var v1 = mySetting.MapAccountLockout?.First(e => e.Key == "NIDoubleLoginAllowed").Value;
                    if (v1 == "false")
                    {
                        var sessionId = Guid.NewGuid().ToString();
                        var userSessionList = await _context.UserSessions.Where(e => e.UserId == user.Id).ToListAsync();

                        if (userSessionList.Count <= 0)
                        {
                            var userSession = new UserSession
                            {
                                SessionId = sessionId,
                                UserId = user.Id,
                                LastActive = DateTimeOffset.Now
                            };

                            _context.UserSessions.Add(userSession);
                            await _context.SaveChangesAsync();

                            authClaims.Add(new Claim(JwtRegisteredClaimNames.Nonce, sessionId));
                        }
                        else
                        {
                            result.errorCode = "5";
                            result.message = "重複登入";
                            throw new Exception();
                        }
                    }

                    var v3 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainRoles").Value;
                    if (v3 == "true" || v3 == null)
                    {
                        foreach (string role in userRoles)
                        {
                            authClaims.Add(new Claim(ClaimTypes.Role, role));
                        }
                    }

                    var user_claims = await _userManager.GetClaimsAsync(user);
                    foreach (Claim claim in user_claims)
                    {
                        var v2 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainClaims").Value;
                        if (v2 == "all")
                        {
                            authClaims.Add(claim);
                        }
                        else if (v2 == "none")
                        {
                        }
                        else if (v2 == "NI")
                        {
                            if (claim.Type.StartsWith("NI")) authClaims.Add(claim);
                        }
                        else
                        {
                            if (!claim.Type.StartsWith("NI")) authClaims.Add(claim);
                        }
                    }

                    JwtSecurityToken token;
                    string refreshToken;
                    if (userRoles.Contains("JWTRefresh"))
                    {
                        token = CreateToken(authClaims, "JWTRefresh");
                        refreshToken = GenerateRefreshToken();
                        _ = int.TryParse(_config["JWTRefresh:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);
                        user.RefreshToken = refreshToken;
                        user.RefreshTokenExpiryTime = DateTimeOffset.Now.AddDays(refreshTokenValidityInDays);
                    }
                    else
                    {
                        token = CreateToken(authClaims);
                        refreshToken = "";
                        user.RefreshToken = refreshToken;
                        user.RefreshTokenExpiryTime = DateTimeOffset.Now.AddDays(0);
                    }

                    await _userManager.UpdateAsync(user);

                    result.errorCode = "0";
                    result.message = "登入成功";
                    result.token = new JwtSecurityTokenHandler().WriteToken(token);
                    result.refreshToken = refreshToken;
                    result.expiration = user.RefreshTokenExpiryTime;
                    result.expirationString = user.RefreshTokenExpiryTime.ToString("yyyyMMddHHmmssfff");

                    _trace.Index2 = result.token;

                    SetAccessTokenCookie(result.token); // ✅ LoginEx 也寫 cookie
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "用戶名和密碼不匹配";
                    ClearAccessTokenCookie();
                }
            }
            catch
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯，請通知管理員";
                }
                ClearAccessTokenCookie();
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        [HttpPost]
        private async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            var userExists = await _userManager.FindByNameAsync(model.Username);
            if (userExists != null)
                return StatusCode(StatusCodes.Status500InternalServerError, new RefreshResponse { Status = "Error", Message = "User already exists!" });

            Custom_IdentityUser user = new()
            {
                Email = model.Email,
                SecurityStamp = Guid.NewGuid().ToString(),
                UserName = model.Username
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
                return StatusCode(StatusCodes.Status500InternalServerError, new RefreshResponse { Status = "Error", Message = "User creation failed! Please check user details and try again." });

            return Ok(new RefreshResponse { Status = "Success", Message = "User created successfully!" });
        }

        [HttpPost]
        private async Task<IActionResult> RegisterAdmin([FromBody] RegisterModel model)
        {
            var userExists = await _userManager.FindByNameAsync(model.Username);
            if (userExists != null)
                return StatusCode(StatusCodes.Status500InternalServerError, new RefreshResponse { Status = "Error", Message = "User already exists!" });

            Custom_IdentityUser user = new()
            {
                Email = model.Email,
                SecurityStamp = Guid.NewGuid().ToString(),
                UserName = model.Username
            };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
                return StatusCode(StatusCodes.Status500InternalServerError, new RefreshResponse { Status = "Error", Message = "User creation failed! Please check user details and try again." });

            if (!await _roleManager.RoleExistsAsync(UserRoles.Admin))
                await _roleManager.CreateAsync(new IdentityRole(UserRoles.Admin));
            if (!await _roleManager.RoleExistsAsync(UserRoles.User))
                await _roleManager.CreateAsync(new IdentityRole(UserRoles.User));

            if (await _roleManager.RoleExistsAsync(UserRoles.Admin))
                await _userManager.AddToRoleAsync(user, UserRoles.Admin);
            if (await _roleManager.RoleExistsAsync(UserRoles.Admin))
                await _userManager.AddToRoleAsync(user, UserRoles.User);

            return Ok(new RefreshResponse { Status = "Success", Message = "User created successfully!" });
        }

        /// <summary>
        /// 刷新令牌以生成新的訪問令牌
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<RefreshResult_Model> RefreshToken(TokenModel? tokenModel)
        {
            if (tokenModel is null)
            {
                return new RefreshResult_Model()
                {
                    errorCode = "3",
                    message = "缺少訪問令牌",
                };
            }

            string? accessToken = tokenModel.AccessToken;
            string? refreshToken = tokenModel.RefreshToken;

            _trace.Index1 = tokenModel.RefreshToken;
            _trace.Index2 = tokenModel.AccessToken;

            var principal = GetPrincipalFromExpiredToken(accessToken);
            if (principal == null)
            {
                return new RefreshResult_Model()
                {
                    errorCode = "1",
                    message = "訪問令牌無效",
                };
            }

#pragma warning disable CS8600
#pragma warning disable CS8602
            string username = principal.Identity.Name;
#pragma warning restore CS8602
#pragma warning restore CS8600

            var user = await _userManager.FindByNameAsync(username);

            if (user == null || user.RefreshToken != refreshToken || user.RefreshTokenExpiryTime <= DateTimeOffset.Now)
            {
                ClearAccessTokenCookie();
                return new RefreshResult_Model()
                {
                    errorCode = "2",
                    message = "刷新令牌無效",
                };
            }

            _trace.Index1 = user.UserName;

            var userRoles = await _userManager.GetRolesAsync(user);

            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName + ""),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName + ""),
            };

            foreach (var userRole in userRoles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, userRole));
            }

            var nonce = GetSessionIdFromExpiredToken(accessToken);
            if (nonce != null)
                authClaims.Add(new Claim(JwtRegisteredClaimNames.Nonce, nonce));

            JwtSecurityToken newAccessToken = CreateToken(authClaims, "JWTRefresh");
            string newRefreshToken = GenerateRefreshToken();
            _ = int.TryParse(_config["JWTRefresh:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);
            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiryTime = DateTimeOffset.Now.AddDays(refreshTokenValidityInDays);

            await _userManager.UpdateAsync(user);

            RefreshResult_Model result = new()
            {
                errorCode = "0",
                message = "刷新成功",
                token = new JwtSecurityTokenHandler().WriteToken(newAccessToken),
                refreshToken = user.RefreshToken,
                expiration = user.RefreshTokenExpiryTime,
                expirationString = user.RefreshTokenExpiryTime.ToString("yyyyMMddHHmmssfff")
            };

            SetAccessTokenCookie(result.token); // ✅ 刷新後更新 cookie
            SaveTrace(int.Parse(result.errorCode), result.message);

            return result;
        }

        /// <summary>
        /// 清除給定用戶的刷新令牌
        /// </summary>
        [Authorize]
        [HttpPost]
        [Trace]
        public async Task<Result_Model> Revoke(string username)
        {
            Result_Model result = new();

            var user = await _userManager.FindByNameAsync(username);
            if (user == null)
            {
                result.errorCode = "1";
                result.message = "無效的用戶名";
                return result;
            }

            user.RefreshToken = null;
            await _userManager.UpdateAsync(user);

            ClearAccessTokenCookie(); // ✅
            return result;
        }

        /// <summary>
        /// Clear the refresh token of all users
        /// </summary>
        [Authorize]
        [HttpPost]
        [Trace]
        public async Task<Result_Model> RevokeAll()
        {
            Result_Model result = new();
            var users = _userManager.Users.ToList();
            foreach (var user in users)
            {
                user.RefreshToken = null;
                await _userManager.UpdateAsync(user);
            }

            ClearAccessTokenCookie(); // ✅
            return result;
        }

        private void SetAccessTokenCookie(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return;

            Response.Cookies.Append(AccessTokenCookieName, token, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax, // 跨站時改 None + Secure
                Expires = DateTimeOffset.UtcNow.AddMinutes(AccessTokenCookieExpireMinutes),
                IsEssential = true
            });
        }

        private void ClearAccessTokenCookie()
        {
            Response.Cookies.Delete(AccessTokenCookieName, new CookieOptions
            {
                Path = "/",
                Secure = true,
                SameSite = SameSiteMode.Lax
            });
        }

        private JwtSecurityToken CreateToken(List<Claim> authClaims, string prefix = "JWT")
        {
            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:Secret"]));
            _ = int.TryParse(_config[prefix + ":TokenValidityInMinutes"], out int tokenValidityInMinutes);

            var token = new JwtSecurityToken(
                issuer: _config[prefix + ":ValidIssuer"],
                audience: _config[prefix + ":ValidAudience"],
                expires: DateTime.UtcNow.AddMinutes(tokenValidityInMinutes),
                claims: authClaims,
                signingCredentials: new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256)
            );

            return token;
        }

        private static string GenerateRefreshToken()
        {
            var randomNumber = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private ClaimsPrincipal? GetPrincipalFromExpiredToken(string? token)
        {
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:Secret"])),
                ValidateLifetime = false
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out SecurityToken securityToken);
            if (securityToken is not JwtSecurityToken jwtSecurityToken ||
                !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                throw new SecurityTokenException("Invalid token");
            }

            return principal;
        }

        private string? GetSessionIdFromExpiredToken(string? token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            try
            {
                var decodedToken = tokenHandler.ReadJwtToken(token);
                var nonce = decodedToken.Claims.FirstOrDefault(c => c.Type == "nonce")?.Value;
                return nonce;
            }
            catch
            {
                return null;
            }
        }

        #endregion refresh token

        #region login trace related
        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKLogin(string? username = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;
                var item = _context.ControllerTraces.Where(e =>
                    (e.ActionName == "LoginEx" || e.ActionName == "Login" || e.ActionName == "SpecialLogin")
                    && (e.Index1 == username)
                    && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId);

                var v = item.First();
                if (item.Count() > 1) v = item.Skip(1).First();
                return v?.Req_Timestamp;
            }
            catch
            {
                return null;
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<DateTimeOffset?> LastLogin(string? username = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

                var item = _context.ControllerTraces.Where(e =>
                        (e.ActionName == "LoginEx" || e.ActionName == "Login" || e.ActionName == "SpecialLogin")
                        && (e.Index1 == username))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item.Count();
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch
            {
                return null;
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastLoginSameIP(string? username = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

                var Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString();

                var item = _context.ControllerTraces.Where(e =>
                        (e.ActionName == "LoginEx" || e.ActionName == "Login" || e.ActionName == "SpecialLogin")
                        && (e.Req_RemoteIP == Req_RemoteIP)
                        && (e.Index1 == username))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item.Count();
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch
            {
                return null;
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastLogout(string? username = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

                var item = _context.ControllerTraces.Where(e =>
                        (e.ActionName == "Logout")
                        && (e.P_Name == null ? false : e.P_Name == username)
                        && (e.Res_Code == "0"))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item.Count();
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKAction(string? username = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

                var item = _context.ControllerTraces.Where(e =>
                        (e.P_Name == null
                            ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin")
                            : e.P_Name == username)
                        && (e.Res_Code == "0"))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item?.Count ?? 0;
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch
            {
                return null;
            }
        }

        [HttpGet]
        public async Task<DateTimeOffset?> LastOKActionInDays(int nDays = 30, string? username = "")
        {
            ClaimsPrincipal cp = HttpContext.User;
            if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

            DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
            try
            {
                var item = _context.ControllerTraces.Where(e =>
                        (e.P_Name == null
                            ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin")
                            : e.P_Name == username)
                        && (e.Req_Timestamp >= dtBegin)
                        && (e.Res_Code == "0"))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item?.Count ?? 0;
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch
            {
                return null;
            }
        }

        [HttpGet]
        public async Task<DateTimeOffset?> LastOKActionInSeconds(Identity_DbContext context, int nSeconds = 1800, string? username = "")
        {
            if (string.IsNullOrEmpty(username)) return null;

            DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(0, 0, nSeconds);
            try
            {
                var item = context.ControllerTraces.Where(e =>
                        (e.P_Name == null
                            ? ((e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") && (e.Index1 == username))
                            : e.P_Name == username)
                        && (e.Req_Timestamp >= dtBegin)
                        && ((e.Res_Code == "0") || (e.Res_Code == "200")))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item?.Count ?? 0;
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKActionSameIPInDays(int nDays = 30, string? username = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

                var Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString();

                DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
                var item = _context.ControllerTraces.Where(e =>
                        (e.P_Name == null
                            ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin")
                            : e.P_Name == username)
                        && (e.Req_Timestamp >= dtBegin)
                        && (e.Req_RemoteIP == Req_RemoteIP)
                        && (e.Res_Code == "0"))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item?.Count ?? 0;
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch
            {
                return null;
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKActionSameIPandPortInDays(int nDays = 30, string? username = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

                var Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString();
                var Req_RemotePort = HttpContext.Connection.RemotePort.ToString();

                DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
                var item = _context.ControllerTraces.Where(e =>
                        (e.P_Name == null
                            ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin")
                            : e.P_Name == username)
                        && (e.Req_Timestamp >= dtBegin)
                        && (e.Req_RemoteIP == Req_RemoteIP)
                        && (e.Req_RemotePort == Req_RemotePort)
                        && (e.Res_Code == "0"))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var cnt = item?.Count ?? 0;
                if (cnt > 0)
                {
                    if (cnt == 1) return item[0].Req_Timestamp;
                    var v = item.Skip(1).First();
                    return v?.Req_Timestamp;
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch
            {
                return null;
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<double?> IdleActionSameIPInDays(int nDays = 30, string? username = "", string Req_RemoteIP = "")
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;
                if (string.IsNullOrEmpty(username)) username = cp.Identity?.Name;

                DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
                var item = _context.ControllerTraces.Where(e =>
                        (e.P_Name == null
                            ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin")
                            : e.P_Name == username)
                        && (e.Req_Timestamp >= dtBegin)
                        && (e.Req_RemoteIP == Req_RemoteIP)
                        && (e.Res_Code == "0"))
                    .OrderByDescending(e => e.ControllerTraceId).ToList();

                var v = item == null ? null : item.First();
                if (v != null)
                {
                    var span = DateTimeOffset.Now - v.Req_Timestamp;
                    return span?.TotalSeconds;
                }
                else if (username == "admin") return 0;
                else return null;
            }
            catch
            {
                return null;
            }
        }
        #endregion login trace related
    }
}