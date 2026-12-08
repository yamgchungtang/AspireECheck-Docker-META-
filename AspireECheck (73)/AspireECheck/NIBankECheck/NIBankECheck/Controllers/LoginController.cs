using System;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.JsonPatch.Internal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.CodeAnalysis.Elfie.Model.Strings;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json.Linq;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.InputModels;
using NIGateV3._1.OutputModels;
using NLog;
using NuGet.Common;
using static NIGateV3._1.InputModels.InputLoginDt;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;


#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIGateV3._1.Controllers
{
    /// <summary>
    /// LoginController 負責使用者驗證與 JWT 刷新。主要 API 包含：Login（帳密登入）、LoginEx（回傳 access/refresh token）、SpecialLogin/SpecialLogout（外部/臨時登入）、RefreshToken、Logout、Revoke/RevokeAll。另含 Identity 初始化、角色/claim 處理與多種登入/登出／追蹤時間查詢（如 LastLogin、LastOKActionInDays）。
    /// </summary>
    //[Route("/[controller]/[action]")]
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    public class LoginController : NIController
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly Identity_DbContext _context;
        private readonly SignInManager<Custom_IdentityUser> _signInManager;
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly /*IConfiguration*/IYTBConfig _config;

        private string remoteIP = "";
        public LoginController(Identity_DbContext context,
            SignInManager<Custom_IdentityUser> signInManager,
            UserManager<Custom_IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            /*IConfiguration */IYTBConfig config)
        {
            _context = context;
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _config = config;
        }

        /// <summary>
        /// 登入帳號 外部認證服務的特殊登入。
        /// </summary>
        /// <param name="userData"></param>
        /// <returns></returns>
        /// <remarks>_trace.Index1 = login.UserName; 回傳訊息: 0,登入成功, 1 需要雙重密碼, 2帳號已被鎖住, 3 密碼錯誤, 4 帳號錯誤, 5 重複登入, 6 沒有使用帳號的日期太久了, 7 無效的日期時間字符串, 8 刪除BCLastSignedInDate失敗, 9 新增BCLastSignedInDate失敗 10 保護檢查失敗</remarks>
        //[HttpPost]
        //[Trace]
        //[AllowAnonymous]
        //public async Task<LoginResult_Model> SpecialLogin([FromBody] UserConfirmData userData)
        //{
        //    MySetting mySetting = new();

        //    LoginResult_Model result = new();

        //    remoteIP = userData.IP;

        //    string strErrorCheck = UseEBag.Decrypt(userData.strError_Message, "REDACTED_CONFIGURE_LOCALLY");
        //    if (strErrorCheck != userData.userID)
        //    {
        //        result.errorCode = "10";
        //        result.message = "保護檢查失敗";

        //        return result;

        //    }
        //    var userExit = await _userManager.FindByNameAsync(userData.userID);
        //    if (userExit != null)
        //    {
        //        await _userManager.DeleteAsync(userExit);
        //    }

        //    await IdentitOneShot(userData);

        //    InputLoginDt login = new();
        //    login.UserName = userData.userID;
        //    login.Uid = remoteIP;// userData.userID;
        //    login.Password = "REDACTED_CONFIGURE_LOCALLY";
        //    result = await Login(login);

        //    return result;
        //}

        /// <summary>
        /// 登入帳號 外部認證服務的特殊登入。
        /// </summary>
        /// <param name="userData"></param>
        /// <returns></returns>
        /// <remarks>_trace.Index1 = login.UserName; 回傳訊息: 0,登入成功, 1 需要雙重密碼, 2帳號已被鎖住, 3 密碼錯誤, 4 帳號錯誤, 5 重複登入, 6 沒有使用帳號的日期太久了, 7 無效的日期時間字符串, 8 刪除BCLastSignedInDate失敗, 9 新增BCLastSignedInDate失敗 10 保護檢查失敗</remarks>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<LoginResult_Model> SpecialLoginECheck([FromBody] ECheckLoginData userData, CancellationToken ct = default)
        {
            MySetting mySetting = new();

            LoginResult_Model result = new();

            remoteIP = userData.IP;

            string strErrorCheck = UseEBag.Decrypt(userData.strError_Message, "REDACTED_CONFIGURE_LOCALLY");
            if (strErrorCheck != userData.drwrAcctNo)
            {
                result.errorCode = "10";
                result.message = "保護檢查失敗";

                return result;

            }
            var userExit = await _userManager.FindByNameAsync(userData.drwrAcctNo);
            if (userExit != null)
            {
                await _userManager.DeleteAsync(userExit);
            }

            await IdentitOneShot(userData);

            InputLoginDt login = new();
            login.UserName = userData.drwrAcctNo;
            login.Uid = remoteIP;// userData.userID;
            login.Password = "REDACTED_CONFIGURE_LOCALLY";
            var l  = await Login(login, ct);
            result = l.Value; // await Login(login);

            return result;
        }


        private async Task IdentitOneShot(ECheckLoginData userData)
        {

            //建立使用者 robert
            Custom_IdentityUser NewUser = new()
            {
                UserName = /*"robert"*/userData.drwrAcctNo,
                Uid = /*"robert"*/userData.IP,
                //Uname = /*"robert"*/userData.payeeBkCod,
                Companycode = userData.payingBkCod,
                Ugroup = userData.group,
                //Res1 = userData.payeeNo,
                //Res2 = userData.payeeIdNo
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

        /// <summary>
        /// 登出帳號 目前無使用
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        [Authorize]

        public async Task<ActionResult<Result_Model>> SpecialLogout(CancellationToken ct = default)
        {
            Result_Model result = new();

            ClaimsPrincipal cp = HttpContext.User;  // the current login user
            var username = cp.Identity.Name;

            var userExit = await _userManager.FindByNameAsync(username);
            if (userExit != null)
            {
                await _userManager.DeleteAsync(userExit);
            }

            string s = HttpContext.Request.Headers.Authorization.ToString();
            s.SkipWhile(e => e != ' ').Skip(1);
            //_trace.Index2 = s;
            Add("token", s);


            await _signInManager.SignOutAsync();
            SaveTrace(int.Parse(result.errorCode), result.message);
            return Ok(result);

        }


        // 類別層級靜態欄位（只建立一次）
        private static readonly System.Text.Json.JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            // 可依需求加入其他選項：
            // DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            // NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
        };
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResult_Model>> LoginRaw([FromBody] System.Text.Json.JsonElement loginElement, CancellationToken ct = default)
        {
            InputLoginDt login = new();
            try
            {
               login = System.Text.Json.JsonSerializer.Deserialize<InputLoginDt>(
                   loginElement.GetRawText(), _jsonOptions)
                   ?? throw new ArgumentNullException("無法解析登入資料");
                return  await Login(login, ct);
            }
            catch (Exception ex)
            {
                LoginResult_Model result = new();
                result.errorCode = "11";
                result.message = "無法解析輸入的登入資料，請確認格式是否正確";
                SaveTrace(int.Parse(result.errorCode), result.message);
                return Ok(result);
            }
        }

        /// <summary>
        /// 登入帳號 (Authorize Role), 用戶數據沒有改變。
        /// 使用UserName Password
        /// </summary>
        /// <param name="login"></param>
        /// <returns></returns>
        /// <remarks>_trace.Index1 = login.UserName; 回傳訊息: 0,登入成功, 1 需要雙重密碼, 2帳號已被鎖住, 3 密碼錯誤, 4 帳號錯誤, 5 重複登入, 6 沒有使用帳號的日期太久了, 7 無效的日期時間字符串, 8 刪除BCLastSignedInDate失敗, 9 新增BCLastSignedInDate失敗</remarks>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResult_Model> >Login(InputLoginDt login, CancellationToken ct = default)
        {
            MySetting mySetting = new();

            LoginResult_Model result = new();

            _trace.Index1 = login.UserName;
            if (login.Uid != "" && login.Uid != null) remoteIP = login.Uid;
            var items = login.Uid?.Split(":");
            _trace.Req_RemoteIP = items[0];// login.Uid;
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0";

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
                            TempData["CurrentUserName"] = user.UserName;
                            TempData["CurrentUserID"] = user.Uid;

                            JwtSecurityToken token = CreateToken(claims, "JWT");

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
                            var idleDays = int.Parse(mySetting.MapAccountLockout?.First(e => e.Key == "NIMaxIdleDaysAllowed").Value);
                            // if (idleDays != "0") //; true;
                            {
                                DateTimeOffset dtNow = DateTime.Now;

                                //DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), login.UserName);

                                if (idleDays > 0 && await LastOKActionInDays(idleDays, user.UserName, ct) is null)
                                {
                                    if (login.UserName != "admin")
                                    {
                                        result.errorCode = "6";
                                        result.message = $"沒有使用帳號的日期太久了, 超過{idleDays}天";
                                        throw (new Exception());
                                    }
                                }


                                //DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), login.UserName);
                                //if (login.UserName != "admin" && dt == null)
                                //{
                                //    result.errorCode = "6";
                                //    result.message = $"沒有使用帳號的日期太久了, 超過{v}天";
                                //    throw (new Exception());
                                //}

                                // if (dt == null)
                                //if (login.UserName != "admin" /*&& dt == null*/)
                                //{
                                //    result.errorCode = "6";
                                //    result.message = $"沒有使用帳號的日期太久了, 超過{idleDays}天";
                                //    throw (new Exception());
                                //}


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
                            Add("token", result.token);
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
            SaveTrace(int.Parse(result.errorCode), result.message);
            return Ok(result);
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

                    if (type != null && type != "")
                    {
                        var v = claims.Where(e => e.Value == type).ToList();
                        claims = v;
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
        /// <returns></returns>
        [HttpPost]
        [Trace]
        [Authorize]
        //public IActionResult Logout()
        //{
        //    return StatusCode(404, "Logout");
        //}

        // public async Task<IActionResult> Logout()
        public async Task<Result_Model> Logout()
        {
            Result_Model result = new();
            //bool rr =  _signInManager.IsSignedIn(_signInManager.Context.User);

            string s = HttpContext.Request.Headers.Authorization.ToString();
            s.SkipWhile(e => e != ' ').Skip(1);
            //_trace.Index2 = s;
            Add("token", s);
            await _signInManager.SignOutAsync();

            //bool r = _signInManager.IsSignedIn(_signInManager.Context.User);
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;

            //return StatusCode(404, "Logout");
            //_logger.LogInformation(4, "User logged out.");
            //return RedirectToAction(nameof(HomeController.Index), "Home"
        }
        /// <summary>
        /// Check Token是否還可以用(Authorize)
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        [Authorize]//檢查Token
        public LoginResult_Model LoginCheck(CancellationToken ct = default)
        {
            LoginResult_Model result = new();
            return result;
        }

        //建立假資料使用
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
        //EndLine======================


        #region refresh token

        //The default user is Username="robert", Password="REDACTED_CONFIGURE_LOCALLY", Roles="super,uu,user,JWTRefresh". If robert not exist, this will create one. Expire in token is UTC time
        /// <summary>
        /// 登入帳號 , 生成訪問令牌和刷新令牌,  Ref: https://www.c-sharpcorner.com/article/jwt-authentication-with-refresh-tokens-in-net-6-0/
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        /// <remarks> 回傳訊息 0:登入成功 1:用戶名和密碼不匹配 6: 沒有使用帳號的日期太久了 10: 帳號不存在 . 刷新令牌的過期時間為 UTC 時間</remarks>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        //[Route("login")]
        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDt model, CancellationToken ct = default)
        {
            RefreshResult_Model result = new();
            MySetting mySetting = new();
            try
            {
                _trace.Index1 = model.UserName;
                var user = await _userManager.FindByNameAsync(model.UserName);
                if (user == null)
                {
                    if (model.UserName?.ToLower() == "robert")
                    {
                        await IdentityInitial();//建立user:robert//role:user,uu,super//robert:add role
                        user = await _userManager.FindByNameAsync(model.UserName);
                    }
                    else
                    {
                        result.errorCode = "10";
                        result.message = "帳號不存在";
                        throw (new Exception());
                    }
                }

                if (user != null && await _userManager.CheckPasswordAsync(user, model.Password))
                {
                    // check if "NIDoubleLoginAllowed"
                    var v1 = mySetting.MapAccountLockout?.First(e => e.Key == "NIDoubleLoginAllowed").Value;
                    bool br = false;
                    if (v1 == "false")  // no double login for the same user
                    {
                        var rr = TempData.ContainsKey("CurrentUserName");
                        if (rr)
                        {
                            //try
                            //{
                            //    br = ((string?)TempData.Peek("CurrentUserName")) == user.UserName;
                            //    if (br == false)
                            //    {
                            //        TempData["CurrentUserName"] = user.UserName;
                            //        TempData["CurrentUserID"] = user.Uid;
                            //    }
                            //}
                            //catch (Exception ex)
                            //{
                            //    br = false;
                            //}

                            //if (br == true)
                            //{
                            //    result.errorCode = "5";
                            //    result.message = "重複登入";
                            //    throw (new Exception());
                            //}
                        }
                        else
                        {

                        }
                    }
                    // Update "BCLastSignedInDate" of this user
                    var v = mySetting.MapAccountLockout?.First(e => e.Key == "NIMaxIdleDaysAllowed").Value;
                    if (v != "0") //; true;
                    {

                        DateTimeOffset dtNow = DateTime.Now;

                        DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), model.UserName, ct);
                        
                        if (model.UserName != "admin" && dt == null)
                            {
                            result.errorCode = "6";
                            result.message = $"沒有使用帳號的日期太久了, 超過{v}天";
                            throw (new Exception());
                        }

                        //DateTimeOffset dt = DateTime.Now;
                        //string ddd = (dt.DateTime).ToString();

                        //var listValues = await GetUserClaimValues(model.Username, "BCLastSignedInDate");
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
                    var userRoles = await _userManager.GetRolesAsync(user);
                    var authClaims = new List<Claim>
                    {
                        //new Claim(ClaimTypes.Name, user.UserName),
                        //new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                         new Claim(JwtRegisteredClaimNames.Sub, user.UserName + ""),
                         new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                         new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName + ""),
                         new Claim(JwtRegisteredClaimNames.Aud, remoteIP)
                    };


                    //string roles_string = "";
                    var v3 = mySetting.MapAccountLockout?.First(e => e.Key == "NIJWTContainRoles").Value;
                    if (v3 == "true" || v3 == null)
                    {
                        foreach (string role in userRoles)
                        {
                            authClaims.Add(new Claim(/*"roles"*/ClaimTypes.Role, role));
                            //roles_string += role + ",";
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
                            if (claim.Type.StartsWith("NI"))
                            {
                                authClaims.Add(claim);
                            }
                        }
                        else
                        {
                            if (!claim.Type.StartsWith("NI"))
                            {
                                authClaims.Add(claim);
                            }
                        }
                    }
                    //foreach (var userRole in userRoles)
                    //{
                    //    authClaims.Add(new Claim(ClaimTypes.Role, userRole));
                    //}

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
                        refreshToken = ""; // GenerateRefreshToken();
                                           //_ = int.TryParse(_config["JWT:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);
                        user.RefreshToken = refreshToken;
                        user.RefreshTokenExpiryTime = DateTimeOffset.Now.AddDays(0/*refreshTokenValidityInDays*/);
                    }

                    await _userManager.UpdateAsync(user);
                    DateTime localTime1 = token.ValidTo;
                    localTime1 = DateTime.SpecifyKind(localTime1, DateTimeKind.Utc);
                    DateTimeOffset localTime2 = localTime1;

                    //return Ok(new RefreshResult_Model()
                    //return new RefreshResult_Model()
                    {
                        result.errorCode = "0";
                        result.message = "登入成功";
                        result.token = new JwtSecurityTokenHandler().WriteToken(token);
                        result.refreshToken = refreshToken;
                        result.expiration = user.RefreshTokenExpiryTime;//localTime2;//token.ValidTo
                        result.expirationString = user.RefreshTokenExpiryTime.ToString("yyyyMMddHHmmssfff"); // localTime2.ToString("yyyyMMddHHmmssfff");

                        //_trace.Index2 = result.token;
                        Add("token", result.token);
                    }
                    ;
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "用戶名和密碼不匹配";

                    //return Unauthorized("Username and password not matched");
                }
                //return Unauthorized();
            }
            catch (Exception ex)
            {
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// Create a new user 
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        //[Route("register")]
        /*public*/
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
        //[Route("register-admin")]
        /*public*/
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
            {
                await _userManager.AddToRoleAsync(user, UserRoles.Admin);
            }
            if (await _roleManager.RoleExistsAsync(UserRoles.Admin))
            {
                await _userManager.AddToRoleAsync(user, UserRoles.User);
            }
            return Ok(new RefreshResponse { Status = "Success", Message = "User created successfully!" });
        }

        /// <summary>
        /// 刷新令牌以生成新的訪問令牌 
        /// </summary>
        /// <param name="tokenModel"></param>
        /// <returns></returns>
        /// <remarks>回傳訊息 0:刷新成功 1:訪問令牌無效 2:刷新令牌無效 3:缺少訪問令牌. 刷新令牌的過期時間為 UTC 時間</remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        //[Route("refresh-token")]
        // public async Task<IActionResult> RefreshToken(TokenModel tokenModel, CancellationToken ct = default)
        //     Task<RefreshResult_Model>
        public async Task<RefreshResult_Model> RefreshToken(TokenModel? tokenModel, CancellationToken ct = default)
        {
            if (tokenModel is null)
            {
                //return /*BadRequest*/("Invalid client request");

                RefreshResult_Model result1 = new RefreshResult_Model()
                {
                    errorCode = "3",
                    message = "缺少訪問令牌",

                };
                return /*BadRequest*/(result1);
            }

            string? accessToken = tokenModel.AccessToken;
            string? refreshToken = tokenModel.RefreshToken;

            _trace.Index1 = tokenModel.RefreshToken;
            //_trace.Index2 = tokenModel.AccessToken;
            Add("token", tokenModel.AccessToken);

            var principal = GetPrincipalFromExpiredToken(accessToken);
            if (principal == null)
            {
                RefreshResult_Model result1 = new RefreshResult_Model()
                {
                    errorCode = "1",
                    message = "訪問令牌秘密錯誤",

                };
                return /*BadRequest*/(result1);

            }


            

#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.
            string username = principal.Identity.Name;
#pragma warning restore CS8602 // Dereference of a possibly null reference.
#pragma warning restore CS8600 // Converting null literal or possible null value to non-nullable type.

            var user = await _userManager.FindByNameAsync(username);

            if (user == null || user.RefreshToken != refreshToken || user.RefreshTokenExpiryTime <= DateTimeOffset.Now)
            {
                RefreshResult_Model result1 = new RefreshResult_Model()
                {
                    errorCode = "2",
                    message = "刷新令牌無效",

                };
                return/* BadRequest*/(result1);
            }


            if (!IsTokenExpired(accessToken))
            {
                RefreshResult_Model result1 = new RefreshResult_Model()
                {
                    errorCode = "4",
                    message = "訪問令牌未過期,刷新令牌未過期",

                };
                return /*BadRequest*/(result1);
            }

            _trace.Index1 = user.UserName;

            var userRoles = await _userManager.GetRolesAsync(user);

            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };

            foreach (var userRole in userRoles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, userRole));
            }

            //var newAccessToken = CreateToken(principal.Claims.ToList());
            //var newRefreshToken = GenerateRefreshToken();

            JwtSecurityToken newAccessToken;
            string newRefreshToken;
            //if (/*userRoles.Contains("JWTRefresh")*/true)
            {
                newAccessToken = CreateToken(authClaims, "JWTRefresh");
                newRefreshToken = GenerateRefreshToken();
                _ = int.TryParse(_config["JWTRefresh:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);
                //user.RefreshToken = refreshToken;
                user.RefreshToken = newRefreshToken;
                user.RefreshTokenExpiryTime = DateTimeOffset.Now.AddDays(refreshTokenValidityInDays);
            }
            //else
            //{
            //    //newAccessToken = CreateToken(authClaims);
            //    //newRefreshToken = GenerateRefreshToken();
            //    //_ = int.TryParse(_config["JWT:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);
            //    //user.RefreshToken = refreshToken;
            //    //user.RefreshTokenExpiryTime = DateTime.Now.AddDays(refreshTokenValidityInDays);
            //    return /*Unauthorized*/(new RefreshResult_Model()
            //    {
            //        errorCode = "1",
            //        message = "Unauthorized",
            //        token = "",
            //        refreshToken = "",
            //        expiration = DateTimeOffset.Now
            //    });
            //}

            user.RefreshToken = newRefreshToken;
            await _userManager.UpdateAsync(user);

            //return new ObjectResult(new
            //{
            //    accessToken = new JwtSecurityTokenHandler().WriteToken(newAccessToken),
            //    refreshToken = newRefreshToken
            //});

            DateTime localTime1 = newAccessToken.ValidTo;
            localTime1 = DateTime.SpecifyKind(localTime1, DateTimeKind.Utc);
            DateTimeOffset localTime2 = localTime1;

            RefreshResult_Model result = new RefreshResult_Model()
            {
                errorCode = "0",
                message = "刷新成功",
                token = new JwtSecurityTokenHandler().WriteToken(newAccessToken),
                refreshToken = user.RefreshToken, //refreshToken ?? "",
                expiration = user.RefreshTokenExpiryTime, //localTime2,//token.ValidTo
                expirationString = user.RefreshTokenExpiryTime.ToString("yyyyMMddHHmmssfff")// localTime2.ToString("yyyyMMddHHmmssfff")
            };

            SaveTrace(int.Parse(result.errorCode), result.message);

            return result/*Ok(result)*/;

            //return Ok(new RefreshResult_Model()
            //{
            //    errorCode = "0",
            //    message = "ok",
            //    token = new JwtSecurityTokenHandler().WriteToken(newAccessToken),
            //    refreshToken = refreshToken ?? "",
            //    expiration = localTime2//token.ValidTo
            //});
        }

        /// <summary>
        /// 清除給定用戶的刷新令牌
        /// </summary>
        /// <param name="username"></param>
        /// <returns></returns>
        /// <remarks>回傳訊息 0:成功 1:無效的用戶名</remarks>
        [Authorize]
        [HttpPost]
        [Trace]
        //[Route("revoke/{username}")]
        //public async Task<IActionResult> Revoke(string username, CancellationToken ct = default)
        public async Task<Result_Model> Revoke(string username, CancellationToken ct = default)
        {
            Result_Model result = new();

            var user = await _userManager.FindByNameAsync(username);
            if (user == null)
            {
                result.errorCode = "1";
                result.message = "無效的用戶名";
                return result;
            } /*return BadRequest("Invalid user name");*/

            user.RefreshToken = null;
            await _userManager.UpdateAsync(user);

            return result;
        }

        /// <summary>
        /// Clear the refresh token of all users
        /// </summary>
        /// <returns></returns>
        [Authorize]
        [HttpPost]
        [Trace]
        //[Route("revoke-all")]
        public async Task<Result_Model> RevokeAll(CancellationToken ct = default)
        {
            Result_Model result = new();
            var users = _userManager.Users.ToList();
            foreach (var user in users)
            {
                user.RefreshToken = null;
                await _userManager.UpdateAsync(user);
            }
            return result;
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
            if (securityToken is not JwtSecurityToken jwtSecurityToken || !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                throw new SecurityTokenException("Invalid token");

            return principal;

        }

        private bool IsTokenExpired(string? token)
        {
            try
            {
                var tokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false,
                    ValidateIssuer = false,
                    ValidateIssuerSigningKey = false,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:Secret"])),
                    ValidateLifetime = true,
                    // Without this, TokenValidationParameters defaults to a 5-minute ClockSkew, while the
                    // live JWT Bearer authentication in Program.cs uses ClockSkew = TimeSpan.Zero. That
                    // mismatch opens a dead zone of up to 5 minutes right after a token's real expiry where
                    // the API already rejects it as expired (401 TOKEN_EXPIRED, strict check) but this method
                    // still says "not expired yet" - so RefreshToken refuses to issue a new one (errorCode
                    // "4", "訪問令牌未過期,刷新令牌未過期") and the client is stuck with a token it can neither
                    // use nor refresh until the 5 minutes pass on their own. Matching ClockSkew here closes
                    // that gap so this check agrees with the one that actually rejected the token.
                    ClockSkew = TimeSpan.Zero
                };

                var tokenHandler = new JwtSecurityTokenHandler();
                var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out SecurityToken securityToken);
                if (securityToken is not JwtSecurityToken jwtSecurityToken || !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                    throw new SecurityTokenException("Invalid token");
                return false;
            }
            catch (Exception e)
            {
                return true;
            }

            

        }

        #endregion refresh token

        #region login trace related
        /// <summary>
        /// 上次登錄成功的日期時間
        /// </summary>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,上次登錄成功的日期時間</remarks>
        [Authorize]
        [HttpGet]
        public async Task<ActionResult<DateTimeOffset?>> LastOKLogin(string? username = "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;
                var item = _context.ControllerTraces.Where(e => (e.ActionName == "LoginEx" || e.ActionName == "Login" || e.ActionName == "SpecialLogin") && (e.Index1 == username) && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId);
                var v = item.First();
                if (item.Count() > 1)
                    v = item.Skip(1).First();
                return Ok(v != null ? v.Req_Timestamp : null);
            }
            catch (Exception ex)
            {
                return Ok(null);
            }
        }
        /// <summary>
        /// 上次登錄的日期時間
        /// </summary>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,上次登錄的日期時間</remarks>
        [Authorize]
        [HttpGet]
        public async Task<ActionResult<DateTimeOffset?>> LastLogin(string? username = "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;

                var item = _context.ControllerTraces.Where(e => (e.ActionName == "LoginEx" || e.ActionName == "Login" || e.ActionName == "SpecialLogin") && (e.Index1 == username)).OrderByDescending(e => e.ControllerTraceId).ToList();
                //var v = item.First();
                //if (item.Count() > 1)
                //	v = item.Skip(1).First();
                //return v != null ? v.Req_Timestamp : null;

                //var item = _context.ControllerTraces.Where(e => (e.ActionName == "LoginEx" || e.ActionName == "Login" || e.ActionName == "SpecialLogin") && (e.Req_RemoteIP == Req_RemoteIP) && (e.Index1 == username)).OrderByDescending(e => e.ControllerTraceId);
                //-----
                //var cnt = item.Count(); //20231206_David
                //-----
                //var v = item.First();
                //return v != null ? v.Req_Timestamp : null;
                //20231206_David(START)_因執行此 AP 前已執行登入相關 AP(已新增一筆該人員(本次)登入紀錄)，故第二筆紀錄才是上次登入紀錄
                var cnt = item.Count(); //20231206_David
                if (cnt > 0)
                {
                    if (cnt == 1) //第一次登入
                        return Ok(item[0].Req_Timestamp);
                    else
                    {
                        var v = item.Skip(1).First();
                        return Ok(v != null ? v.Req_Timestamp : null);
                    }
                }
                else
                    return Ok(null);
            }
            catch (Exception ex) { return Ok(null); }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,相同的IP,上次登錄的日期時間</remarks>
        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastLoginSameIP(string? username = "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;

                var Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString();

                var item = _context.ControllerTraces.Where(e => (e.ActionName == "LoginEx" || e.ActionName == "Login" || e.ActionName == "SpecialLogin")
                && (e.Req_RemoteIP == Req_RemoteIP)
                && (e.Index1 == username)).OrderByDescending(e => e.ControllerTraceId).ToList();
                //var v = item.First();
                //if (item.Count() > 1)
                //	v = item.Skip(1).First();
                //return v != null ? v.Req_Timestamp : null;

                var cnt = item.Count(); //20231206_David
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
                else
                    return null;
            }
            catch (Exception ex)
            {
                return null;
            }

        }
        /// <summary>
        /// 上次登出的日期時間
        /// </summary>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,上次登出的日期時間</remarks>
        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastLogout(string? username = "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;

                var item = _context.ControllerTraces.Where(e => (e.ActionName == "Logout") && (e.P_Name == null ? false : e.P_Name == username) && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId).ToList();
                //var v = item.First();
                //return v != null ? v.Req_Timestamp : null;
                var cnt = item.Count(); //20231206_David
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
                else
                    return null;
            }
            catch { return null; }
        }

        /// <summary>
        /// 最後一次成功跟踪操作
        /// </summary>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,最後一次成功跟踪操作的日期時間</remarks>
        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKAction(string? username = "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;

                var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") : e.P_Name == username)

                && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId).ToList();


                //var v = item.First();
                //return v != null ? v.Req_Timestamp : null;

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
                else
                {
                   return null;
                }
            }
            catch (Exception ex)
            {
                return null;
            }
        }
        /// <summary>
        /// 在設定天數以內,最後一次成功跟踪操作的日期時間
        /// </summary>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <param name="nDays">設定天數</param>
        /// <returns></returns>
        /// <remarks>指定用戶,在設定天數以內,最後一次成功跟踪操作的日期時間</remarks>
        // [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKActionInDays(int nDays = 30, string? username = "", CancellationToken ct = default)
        {
            ClaimsPrincipal cp = HttpContext.User;  // the current login user
            if (username == null || username == "") username = cp.Identity.Name;

            DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
            try
            {
                var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") : e.P_Name == username)
                && (e.Req_Timestamp >= dtBegin) && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId).ToList();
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
                else
                {
                    var ttt = dtBegin.ToString("yyyyMMdd");
                    var query = _userManager.Users;
                    var all = await query.ToListAsync(ct);
                    query = query.Where(e => e.UserName.Equals(username));
                    query = query.Where(e => e.Udate.CompareTo(dtBegin.ToString("yyyyMMdd")) >= 0);
                    if (query.Count() > 0)
                        return DateTimeOffset.ParseExact(query.First().Udate, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);

                    return null;
                }
                   
            }
            catch (Exception ex)
            {
                return null;
            }
        }
        /// <summary>
        /// 相同的IP地址和端口,在設定天數以內,最後一次成功跟踪操作的日期時間
        /// </summary>
        /// <param name="nDays">設定天數</param>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,相同的IP地址和端口,在設定天數以內,最後一次成功跟踪操作的日期時間</remarks>
        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKActionSameIPInDays(int nDays = 30, string? username = "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;

                var Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString();

                DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
                var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") : e.P_Name == username)

                && (e.Req_Timestamp >= dtBegin)
                && (e.Req_RemoteIP == Req_RemoteIP)
                && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId).ToList();
                //var v = item.First();
                //return v != null ? v.Req_Timestamp : null; ;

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
                else
                    return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
        /// <summary>
        /// 相同的IP地址和端口,在設定天數以內,最後一次成功跟踪操作的日期時間
        /// </summary>
        /// <param name="nDays">設定天數</param>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,相同的IP地址和端口,在設定天數以內,最後一次成功跟踪操作的日期時間</remarks>
        [Authorize]
        [HttpGet]
        public async Task<DateTimeOffset?> LastOKActionSameIPandPortInDays(int nDays = 30, string? username = "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;

                var Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString();
                var Req_RemotePort = HttpContext.Connection.RemotePort.ToString();

                DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
                var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") : e.P_Name == username)
                && (e.Req_Timestamp >= dtBegin)
                && (e.Req_RemoteIP == Req_RemoteIP)
                && (e.Req_RemotePort == Req_RemotePort)
                && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId).ToList();

                //var cnt = item.Count();
                //if (cnt <= 0) return null;
                //var v = item.First();
                //return v != null ? v.Req_Timestamp : null;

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
                else
                    return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 最後一次成功跟踪操作到現在的時間跨度（以秒為單位）
        /// </summary>
        /// <param name="nDays">設定天數</param>
        /// <param name="username">指定用戶,如果為 null 或為空空白，則假定當前登錄用戶</param>
        /// <returns></returns>
        /// <remarks>指定用戶,相同的IP地址和端口,在設定天數以內,最後一次成功跟踪操作到現在的時間跨度（以秒為單位）</remarks>
        [Authorize]
        [HttpGet]
        public async Task<double?> IdleActionSameIPInDays(int nDays = 30, string? username = "", string Req_RemoteIP =
            "", CancellationToken ct = default)
        {
            try
            {
                ClaimsPrincipal cp = HttpContext.User;  // the current login user
                if (username == null || username == "") username = cp.Identity.Name;

                //var Req_RemoteIP = HttpContext.Connection.RemoteIpAddress?.ToString();
                //var Req_RemotePort = HttpContext.Connection.RemotePort.ToString();

                DateTimeOffset dtBegin = DateTimeOffset.Now - new TimeSpan(nDays, 0, 0, 0);
                var item = _context.ControllerTraces.Where(e => (e.P_Name == null ? (e.ActionName == "Login" || e.ActionName == "LoginEx" || e.ActionName == "SpecialLogin") : e.P_Name == username) && (e.Req_Timestamp >= dtBegin)
                && (e.Req_RemoteIP == Req_RemoteIP)
                && (e.Res_Code == "0")).OrderByDescending(e => e.ControllerTraceId).ToList();
                //var v = item.First();
                //if (v != null)
                //{
                //	var span = DateTimeOffset.Now - v.Req_Timestamp;
                //	return span?.TotalSeconds;
                //}
                //else return null;
                var v = item == null ? null : item.First();
                if (v != null)
                {
                    var span = DateTimeOffset.Now - v.Req_Timestamp;
                    return span?.TotalSeconds;
                }
                else
                    return null;
            }
            catch (Exception ex)
            {
                return null;
            }

        }
        #endregion login trace related
    }
}
