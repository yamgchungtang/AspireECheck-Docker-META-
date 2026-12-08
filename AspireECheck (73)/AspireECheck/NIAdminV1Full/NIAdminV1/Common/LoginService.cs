using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NIAdminV1.Identity;
using NIAdminV1.InputModels;
using NIAdminV1.OutputModels;
using NLog;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using static NIAdminV1.InputModels.InputLoginDt;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace NIAdminV1.Common
{
    public interface ILoginService
    {
        public Task<LoginResult_Model> SpecialLogin(UserConfirmData userData);
    }
    public class LoginService : ILoginService
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly Identity_DbContext _context;
        private readonly SignInManager<Custom_IdentityUser> _signInManager;
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly /*IConfiguration*/IYTBConfig _config;
        private readonly IHttpContextAccessor _accessor;
        public LoginService(Identity_DbContext context,
            SignInManager<Custom_IdentityUser> signInManager,
            UserManager<Custom_IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IHttpContextAccessor accessor,
            /*IConfiguration*/IYTBConfig config)
        {
            _context = context;
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _accessor = accessor;
            _config = config;
        }


        public async Task<LoginResult_Model> SpecialLogin(UserConfirmData userData)
        {
            MySetting mySetting = new();

            LoginResult_Model result = new();

            var userExit = await _userManager.FindByNameAsync(userData.userID);
            if (userExit != null)
            {
                await _userManager.DeleteAsync(userExit);
            }

            await IdentitOneShot(userData);

            InputLoginDt login = new();
            login.UserName = userData.userID;
            login.Uid = userData.userID;
            login.Password = "REDACTED_CONFIGURE_LOCALLY";
            result = await Login(login);

            return result;
        }

        private async Task IdentitOneShot(UserConfirmData userData)
        {

            //建立使用者 robert
            Custom_IdentityUser NewUser = new()
            {
                UserName = /*"robert"*/userData.userID,
                Uid = /*"robert"*/userData.userID,
                Uname = /*"robert"*/userData.userName,
                Companycode = userData.branchID,
                Ugroup = userData.group
            };
            string Password = "REDACTED_CONFIGURE_LOCALLY";
            //
            var result = await _userManager.CreateAsync(NewUser, Password);
            Custom_IdentityUser user = await _userManager.FindByNameAsync(NewUser.UserName);
            //增加roles

            //var roles = _roleManager.Roles;

            bool userRoleExists = await _roleManager.RoleExistsAsync(userData.group);

            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole
                {
                    Name = userData.group,
                    NormalizedName = userData.group
                });
            }
            //給使用者Roles
            await _userManager.AddToRoleAsync(user, userData.group);

            //變更密碼
            await _userManager.RemovePasswordAsync(user);
            await _userManager.AddPasswordAsync(user, Password);
            _logger.Info("200 : IdentityInitial");
            // SaveTrace(200, "IdentityInitial");
        }

        public async Task<LoginResult_Model> Login(InputLoginDt login)
        {
            MySetting mySetting = new();

            LoginResult_Model result = new();

            //_trace.Index1 = login.UserName;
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
                            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName + "")
                        };
                        //驗證權限
                        var roles = await _userManager.GetRolesAsync(user);
                        if (!roles.Contains("uu") && !roles.Contains("super"))
                        {
                            if (login.UserName?.ToLower() == "robert")
                            {
                                await IdentityInitial();//建立user:robert//role:user,uu,super//robert:add role
                            }

                        }
                        //追加身份, add roles to claims
                        string roles_string = "";
                        var v3 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainRoles").Value;
                        if (v3 == "true" || v3 == null)
                        {
                            foreach (string role in roles)
                            {
                                claims.Add(new Claim(/*"roles"*/ClaimTypes.Role, role));
                                roles_string += role + ",";
                            }
                        }
                        //追加Claim ==>使用Policy, add user claims to claims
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
                                if (claim.Type.StartsWith("NI"))
                                {
                                    claims.Add(claim);
                                }
                            }
                            else
                            {
                                if (!claim.Type.StartsWith("NI"))
                                {
                                    claims.Add(claim);
                                }
                            }
                        }
                        //
                        if (roles_string.Length > 0) roles_string = roles_string.Substring(0, roles_string.Length - 1);

                        // check if "NIDoubleLoginAllowed"
                        //var v1 = mySetting.MapAccountLockout?.First(e => e.Key == "NIDoubleLoginAllowed").Value;
                        //bool br = false;
                        //if (v1 == "false")
                        //{
                        //    var rr = TempData.ContainsKey("CurrentUserName");
                        //    if (rr)
                        //    {
                        //        try { br = ((string?)TempData.Peek("CurrentUserName")) == user.UserName; }
                        //        catch (Exception ex)
                        //        {
                        //            br = false;
                        //        }
                        //    }
                        //}
                        bool br = false;
                        //bool br = ((string?)TempData.Peek("CurrentUserName")) == user.UserName;
                        //br &= (v1 != "true");
                        if (br == true)
                        {
                            result.errorCode = "5";
                            result.message = "重複登入";

                            throw (new Exception());
                        }
                        else
                        {
                            //TempData["CurrentUserName"] = user.UserName;
                            //TempData["CurrentUserID"] = user.Uid;

                            JwtSecurityToken token = CreateToken(claims, "Tokens");

                            ////產生Token
                            //SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(_config["Tokens:Key"] ?? ""));
                            //SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);
                            ////SigningCredentials credentials2 = new(key, SecurityAlgorithms.Aes128KW);
                            //JwtSecurityToken token = new(
                            //    _config["Tokens:Issuer"],
                            //    _config["Tokens:Audience"],
                            //    claims,
                            //    expires: DateTime.UtcNow.AddHours(3),
                            //    signingCredentials: credentials
                            //);
                            //Token寫入Identity
                            //string tokenstr = new JwtSecurityTokenHandler().WriteToken(token);
                            result.errorCode = "0";
                            result.message = "登入成功";
                            // Update "BCLastSignedInDate" of this user
                            var v = mySetting.MapAccountLockout?.First(e => e.Key == "NIMaxIdleDaysAllowed").Value;
                            if (v != "0") //; true;
                            {
                                DateTimeOffset dtNow = DateTime.Now;

                                DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), login.UserName);
                                if (dt == null)
                                {
                                    result.errorCode = "6";
                                    result.message = $"沒有使用帳號的日期太久了, 超過{v}天";
                                    throw (new Exception());
                                }


                                //string ddd = (dt.DateTime).ToString();

                                //var listValues = await GetUserClaimValues(login.UserName, "BCLastSignedInDate");
                                //foreach (var item in listValues)
                                //{
                                //    DateTimeOffset dto;
                                //    if (!DateTimeOffset.TryParse(item, out dto))
                                //    {
                                //        var span = dt - dto;
                                //        if (span.Days > int.Parse(v))
                                //        {
                                //            result.errorCode = "6";
                                //            result.message = $"沒有使用帳號的日期太久了, 超過{v}天";
                                //            throw (new Exception());
                                //        }
                                //        else
                                //        {
                                //            Claim claim = new("BCLastSignedInDate", item);
                                //            IdentityResult claimResult = await _userManager.RemoveClaimAsync(user, claim);
                                //            if (!claimResult.Succeeded)
                                //            {
                                //                result.errorCode = "8";
                                //                result.message = "刪除BCLastSignedInDate失敗";
                                //                foreach (IdentityError? oneitem in claimResult.Errors)
                                //                {
                                //                    result.message += @"<br/>" + oneitem.Code;
                                //                }
                                //                throw (new Exception());
                                //            }
                                //            Claim claim1 = new("BCLastSignedInDate", ddd);
                                //            IdentityResult claimResult1 = await _userManager.AddClaimAsync(user, claim);
                                //            if (!claimResult1.Succeeded)
                                //            {
                                //                result.errorCode = "9";
                                //                result.message = "新增BCLastSignedInDate失敗";
                                //                foreach (IdentityError? oneitem in claimResult.Errors)
                                //                {
                                //                    result.message += @"<br/>" + oneitem.Code;
                                //                }
                                //                throw (new Exception());
                                //            }
                                //        }
                                //    }
                                //    else  //invalide datetime stirng
                                //    {
                                //        result.errorCode = "7";
                                //        result.message = "無效的日期時間字符串(claim type:BCLastSignedInDate)";
                                //        throw (new Exception());
                                //    }

                                //}

                                //{
                                //    Claim claim = new("BCLastSignedInDate", ddd);
                                //    IdentityResult claimResult = await _userManager.AddClaimAsync(user, claim);
                                //}

                            }
                            result.token = new JwtSecurityTokenHandler().WriteToken(token);
                            //_trace.Index2 = result.token;
                        }
                    }
                    else if (passwordCheck.RequiresTwoFactor)
                    {
                        //SaveTrace(400, "重複登入");
                        result.errorCode = "1";
                        result.message = "需要雙重密碼";
                        throw (new Exception());
                    }
                    else if (passwordCheck.IsLockedOut)
                    {
                        result.errorCode = "2";
                        result.message = "帳號已被鎖住";
                        throw (new Exception());
                    }
                    else
                    {
                        if (login.UserName?.ToLower() == "robert")
                        {
                            await IdentityInitial();//建立user:robert//role user uu super//robert 加上role
                        }
                        result.errorCode = "3";
                        result.message = "密碼錯誤";
                        throw (new Exception());
                    }
                }
                else
                {
                    if (login.UserName?.ToLower() == "robert")
                    {
                        await IdentityInitial();//建立user:robert//role:user,uu,super//robert:add role
                    }
                    else
                    {
                        result.errorCode = "4";
                        result.message = "帳號錯誤";
                        throw (new Exception());
                    }
                }
            }
            catch (Exception ex)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯，請通知管理員";
                }

            }
            //SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }


        private async Task IdentityInitial()
        {
            //建立使用者 robert
            Custom_IdentityUser NewUser = new()
            {
                UserName = "robert",
                Uid = "robert",
                Uname = "robert"
            };
            string Password = "REDACTED_CONFIGURE_LOCALLY";
            //
            await _userManager.CreateAsync(NewUser, Password);
            Custom_IdentityUser user = await _userManager.FindByNameAsync(NewUser.UserName);
            //增加roles
            bool userRoleExists = await _roleManager.RoleExistsAsync("user");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole
                {
                    Name = "user",
                    NormalizedName = "user"
                });
            }
            userRoleExists = await _roleManager.RoleExistsAsync("uu");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole
                {
                    Name = "uu",
                    NormalizedName = "uu"
                });
            }
            userRoleExists = await _roleManager.RoleExistsAsync("super");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole
                {
                    Name = "super",
                    NormalizedName = "super"
                });
            }
            userRoleExists = await _roleManager.RoleExistsAsync("JWTRefresh");
            if (!userRoleExists)
            {
                await _roleManager.CreateAsync(new IdentityRole
                {
                    Name = "JWTRefresh",
                    NormalizedName = "JWTRefresh"
                });
            }

            //給使用者Roles
            await _userManager.AddToRoleAsync(user, "user");
            await _userManager.AddToRoleAsync(user, "uu");
            await _userManager.AddToRoleAsync(user, "super");
            await _userManager.AddToRoleAsync(user, "JWTRefresh");
            //變更密碼
            await _userManager.RemovePasswordAsync(user);
            await _userManager.AddPasswordAsync(user, Password);
            _logger.Info("200 : IdentityInitial");
            // SaveTrace(200, "IdentityInitial");
        }
        public async Task<Result_Model> Logout()
        {
            MySetting mySetting = new();

            Result_Model result = new();
            //bool rr =  _signInManager.IsSignedIn(_signInManager.Context.User);
            ClaimsPrincipal cp = _accessor.HttpContext.User;

            string s = _accessor.HttpContext.Request.Headers.Authorization.ToString();
            s.SkipWhile(e => e != ' ').Skip(1);
            //_trace.Index2 = s;

            var v1 = mySetting.MapAccountLockout?.First(e => e.Key == "NIDoubleLoginAllowed").Value;
            if (v1 == "false")
            {
                //ClaimsPrincipal cp = _accessor.HttpContext.User;  // the current login user

                Custom_IdentityUser user;
                var claims = /*User?*/cp.Claims;
                string? currentUerName = /*User?*/cp.Identity.Name;
                if (currentUerName != "")
                {
                    user = await _userManager.FindByNameAsync(currentUerName);
                    var id = user.Id;
                    try
                    {
                        //var userSession = await _context.UserSessions.FindAsync(id);
                        var userSession = await _context.UserSessions.FirstOrDefaultAsync(u => u.UserId == id);
                        if (userSession != null)
                        {
                            _context.UserSessions.Remove(userSession);
                            await _context.SaveChangesAsync();
                        }
                    }
                    catch (Exception ex)
                    {
                    }
                }
            }
            await _signInManager.SignOutAsync();
            return result;

            //return StatusCode(404, "Logout");
            //_logger.LogInformation(4, "User logged out.");
            //return RedirectToAction(nameof(HomeController.Index), "Home"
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

        //public async Task<DateTimeOffset?> LastOKActionInDays(int nDays = 30, string? username = "")
        //{
        //    //ClaimsPrincipal cp = HttpContext.User;  // the current login user
        //    //if (username == null || username == "") username = cp.Identity.Name;

        //    DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
        //    var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx") : e.P_Name == username)
        //    && (e.Req_Timestamp >= dtBegin) && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId);
        //    var v = item.First();
        //    return v != null ? v.Req_Timestamp : null; /*v.Req_Timestamp;*/
        //}


        public async Task<DateTimeOffset?> LastOKActionInDays(int nDays = 30, string? username = "")
        {
            ClaimsPrincipal cp = _accessor.HttpContext.User;  // the current login user

            // ClaimsPrincipal cp = HttpContext.User;  // the current login user
            if (username == null || username == "") username = cp.Identity.Name;

            DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
            try
            {
                var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") : e.P_Name == username)
                && (e.Req_Timestamp >= dtBegin) && (e.Res_Code == "0" || e.Res_Code == "200")).OrderByDescending(e => e.ControllerTraceId).ToList();
                //var v = item.First();
                //return v != null ? v.Req_Timestamp : null; /*v.Req_Timestamp;*/

                var cnt = item != null ? item.Count() : 0; //20231206_David
                if (cnt > 0)
                {
                    if (cnt == 1) //第一次登入
                        return item[0].Req_Timestamp;
                    else
                    {
                        var v = item.Skip(1).First();
                        return v != null ? v.Req_Timestamp : null;
                    }
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<DateTimeOffset?> LastOKActionInSeconds(int nSeconds = 1800, string? username = "")
        {
            ClaimsPrincipal cp = _accessor.HttpContext.User;  // the current login user

            // ClaimsPrincipal cp = HttpContext.User;  // the current login user
            if (username == null || username == "") username = cp.Identity.Name;

            DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(0, 0, nSeconds);
            try
            {
                var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") : e.P_Name == username)
                && (e.Req_Timestamp >= dtBegin) && (e.Res_Code == "0" || e.Res_Code == "200")).OrderByDescending(e => e.ControllerTraceId).ToList();
                //var v = item.First();
                //return v != null ? v.Req_Timestamp : null; /*v.Req_Timestamp;*/

                var cnt = item != null ? item.Count() : 0; //20231206_David
                if (cnt > 0)
                {
                    if (cnt == 1) //第一次登入
                        return item[0].Req_Timestamp;
                    else
                    {
                        var v = item.Skip(1).First();
                        return v != null ? v.Req_Timestamp : null;
                    }
                }
                else if (username == "admin") return DateTimeOffset.Now;
                else return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
    }


}
