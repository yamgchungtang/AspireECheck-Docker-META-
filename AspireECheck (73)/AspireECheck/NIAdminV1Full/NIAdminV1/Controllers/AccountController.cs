
using Elfie.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.DotNet.Scaffolding.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.SqlServer.Server;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.InputModels;
using NIAdminV1.Models;
using NIAdminV1.OutputModels;
using NLog;
using StackExchange.Redis;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using System.Security.Permissions;
using System.Text;
using static System.Collections.Specialized.BitVector32;


#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable API1000 // Action returns undeclared status code

namespace NIAdminV1.Controllers
{
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    //[PermissionFilter]
    //[Authorize]
    [Authorize(Roles = "uu")]
    //[PermissionFilter(Roles = "uu")]
    // MK7B7B73KVHSBRWXL4KMOSSJFJIOO6LM
    public class AccountController : NIController
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<Custom_IdentityUser> _signInManager;
        //private readonly IConfiguration _config;
        private readonly Identity_DbContext _context;
        private readonly IRedisHelper _Redis;
        private readonly INIDictionaryService _dictionary;
        private readonly IYTBConfig _config/*_ytbConfig*/;

        public AccountController(UserManager<Custom_IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            SignInManager<Custom_IdentityUser> signInManager,
            //IConfiguration config,
            IYTBConfig config,
            Identity_DbContext context,
            IRedisHelper redis,
            INIDictionaryService niDic)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _config = config;
            _context = context;
            _Redis = redis;
            _dictionary = niDic;
        }


        #region UserManager
        /// <summary>
        /// 具有某種角色的使用者
        /// </summary>
        /// <param name="userSearchData">UserSearchData, 只有角色名稱(userSearchData.role)是必須的.</param>
        /// <returns>使用者序列</returns>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<UserGridData> GetUsersOnRole([FromBody] UserSearchData userSearchData)
        {

            UserGridData result = new();
            IList<Custom_IdentityUser> list = await _userManager.GetUsersInRoleAsync(userSearchData.role);
            foreach (Custom_IdentityUser item in list)
            {
                InputUserDt userData = new()
                {
                    uid = item.Uid,
                    uname = item.Uname ?? "",
                    UserName = item.UserName ?? ""
                };

                InputUserDt userData1 = new()
                {
                    UserName = userData.UserName
                };
                UserDataDetail d = await GetUserData(userData1);


                InputUserDt userData2 = new()
                {
                    uid = item.Uid ?? "",
                    uname = item.Uname ?? "",
                    UserName = item.UserName ?? "",
                    roles = d.roles,
                    branch = item.Companycode ?? "",
                    claims = d.claims
                };
                result.rows.Add(userData2);
            }
            result.total = result.rows.Count;
            return result;
        }

        /// <summary>
        /// 查詢以獲取用戶數據詳細信息
        /// </summary>
        /// <param name="userQueryData">查詢條件, 空("")成員表示忽略</param>
        /// <returns>UserGridData</returns>
        /// <remarks>
        /// userQueryData.UserName : startsWith
        /// userQueryData.bUserNameExact and userQueryData.UserName : EndsWith
        /// userQueryData.uname : StartsWith
        /// userQueryData.bBranchExact and userQueryData.branch : EndsWith
        /// userQueryData.branch : StartsWith
        /// userQueryData.ubuild :StartsWith;
        /// userQueryData.udateBegin : Greater or equal userQueryData.udateBegin)
        /// userQueryData.udateEnd : Less or Equal userQueryData.udateEnd
        /// </remarks>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<UserGridData> QueryUsers([FromBody] UserQueryData userQueryData)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            UserGridData result = new();

            string strNow = DateTime.Now.ToString("yyyyMMdd");

            var query = _userManager.Users;
            if (userQueryData.UserName != "") query = query.Where(e => e.UserName.StartsWith(userQueryData.UserName));
            if (userQueryData.bUserNameExact && userQueryData.UserName != "") query = query.Where(e => e.UserName.EndsWith(userQueryData.UserName));
            if (userQueryData.uname != "") query = query.Where(e => e.Uname.StartsWith(userQueryData.uname));
            if (userQueryData.bBranchExact && userQueryData.branch != "") query = query.Where(e => e.Companycode.EndsWith(userQueryData.branch));
            if (userQueryData.branch != "") query = query.Where(e => e.Companycode.StartsWith(userQueryData.branch));
            if (userQueryData.ubuild != "") query = query.Where(e => e.Companycode.StartsWith(userQueryData.ubuild));
            if (userQueryData.udateBegin != "") query = query.Where(e => e.Udate.CompareTo(userQueryData.udateBegin) >= 0);
            if (userQueryData.udateEnd != "") query = query.Where(e => e.Udate.CompareTo(userQueryData.udateEnd) <= 0);

            var list = query.ToList();

            if (userQueryData.roles != "")
            {
                char[] separators = { ';', ',', ' ' };
                string[] roleArray = userQueryData.roles.Split(separators);
            }

            Result_Model rm = new Result_Model();
            foreach (Custom_IdentityUser oneUser in list)
            {
                if (userQueryData.roles != "")
                {
                    char[] separators = { ';', ',', ' ' };
                    string[] roleArray = userQueryData.roles.Split(separators);

                    if (userQueryData.bRoleAny == true)
                    {
                        rm = await IsInAnyRole(oneUser.UserName ?? "", roleArray.ToList());
                    }
                    else
                    {
                        rm = await IsInAllRole(oneUser.UserName ?? "", roleArray.ToList());
                    }
                }
                if (rm.errorCode != "0") continue;

                if (userQueryData.claims != "")
                {
                    List<OneClaim> lClaim = new();
                    char[] separators = { ';' };
                    string[] claimArray = userQueryData.claims.Split(separators);
                    foreach (var cstring in claimArray)
                    {
                        var one = cstring.Split(new char[] { ':', ',' });
                        OneClaim claimOne = new OneClaim() { Type = one[0].Trim(), Value = one[1].Trim() };
                        lClaim.Add(claimOne);
                    }
                    if (userQueryData.bClaimAny == true)
                    {
                        rm = await UserHasClaimAny(oneUser.UserName ?? "", lClaim);
                    }
                    else
                    {
                        rm = await UserHasClaimAll(oneUser.UserName ?? "", lClaim);
                    }
                }
                if (rm.errorCode != "0") continue;
                InputUserDt userData = new()
                {
                    uid = oneUser.Uid,
                    uname = oneUser.Uname ?? "",
                    UserName = oneUser.UserName ?? ""
                };

                InputUserDt userData1 = new()
                {
                    UserName = userData.UserName
                };
                UserDataDetail d = await GetUserData(userData1);


                InputUserDt userData2 = new()
                {
                    uid = oneUser.Uid ?? "",
                    uname = oneUser.Uname ?? "",
                    UserName = oneUser.UserName ?? "",
                    roles = d.roles,
                    branch = oneUser.Companycode ?? "",
                    claims = d.claims
                };
                result.rows.Add(userData2);
            }
            result.total = result.rows.Count;
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 查詢用戶數據以進行更新
        /// </summary>
        /// <param name="userQueryData">查詢條件, 空("")成員表示忽略</param>
        /// <returns>List of Custom_IdentityUser</returns>
        /// <remarks>
        /// userQueryData.UserName : startsWith
        /// userQueryData.bUserNameExact and userQueryData.UserName : EndsWith
        /// userQueryData.uname : StartsWith
        /// userQueryData.bBranchExact and userQueryData.branch : EndsWith
        /// userQueryData.branch : StartsWith
        /// userQueryData.ubuild :StartsWith;
        /// userQueryData.udateBegin : Greater or equal userQueryData.udateBegin)
        /// userQueryData.udateEnd : Less or Equal userQueryData.udateEnd
        /// </remarks>
        [HttpPost]

        public List<Custom_IdentityUser> QueryUsersForUpdate([FromBody] UserQueryData userQueryData)
        {
            List<Custom_IdentityUser> resultList = new();
            try
            {
                string strNow = DateTime.Now.ToString("yyyyMMdd");
                var query = _userManager.Users;
                if (userQueryData.UserName != "") query = query.Where(e => e.UserName.StartsWith(userQueryData.UserName));
                if (userQueryData.bUserNameExact && userQueryData.UserName != "") query = query.Where(e => e.UserName.EndsWith(userQueryData.UserName));
                if (userQueryData.uname != "") query = query.Where(e => e.Uname.StartsWith(userQueryData.uname));
                if (userQueryData.branch != "") query = query.Where(e => e.Companycode.StartsWith(userQueryData.branch));
                if (userQueryData.bBranchExact && userQueryData.branch != "") query = query.Where(e => e.Companycode.EndsWith(userQueryData.branch));
                if (userQueryData.ubuild != "") query = query.Where(e => e.Companycode.StartsWith(userQueryData.ubuild));
                if (userQueryData.udateBegin != "") query = query.Where(e => e.Udate.CompareTo(userQueryData.udateBegin) >= 0);
                if (userQueryData.udateEnd != "") query = query.Where(e => e.Udate.CompareTo(userQueryData.udateEnd) <= 0);

                var list = query.ToList();
                Result_Model rm = new Result_Model();
                foreach (Custom_IdentityUser oneUser in list)
                {
                    if (userQueryData.roles != "")
                    {
                        char[] separators = { ';', ',', ' ' };
                        string[] roleArray = userQueryData.roles.Split(separators);

                        if (userQueryData.bRoleAny == true)
                        {
                            rm = IsInAnyRole(oneUser.UserName ?? "", roleArray.ToList()).Result;
                        }
                        else
                        {
                            rm = IsInAllRole(oneUser.UserName ?? "", roleArray.ToList()).Result;
                        }
                    }
                    if (rm.errorCode != "0") continue;

                    if (userQueryData.claims != "")
                    {
                        List<OneClaim> lClaim = new();
                        char[] separators = { ';' };
                        string[] claimArray = userQueryData.claims.Split(separators);
                        foreach (var cstring in claimArray)
                        {
                            var one = cstring.Split(new char[] { ':', ',' });
                            OneClaim claimOne = new OneClaim() { Type = one[0].Trim(), Value = one[1].Trim() };
                            lClaim.Add(claimOne);
                        }
                        if (userQueryData.bClaimAny == true)
                        {
                            rm = UserHasClaimAny(oneUser.UserName ?? "", lClaim).Result;
                        }
                        else
                        {
                            rm = UserHasClaimAll(oneUser.UserName ?? "", lClaim).Result;
                        }
                    }
                    if (rm.errorCode != "0") continue;


                    InputUserDt userData = new()
                    {
                        uid = oneUser.Uid,
                        uname = oneUser.Uname ?? "",
                        UserName = oneUser.UserName ?? ""
                    };

                    InputUserDt userData1 = new()
                    {
                        UserName = userData.UserName
                    };
                    UserDataDetail d = GetUserData(userData1).Result;

                    oneUser.Ugroup = d.roles;
                    oneUser.Res1 = "";

                    var claims = _userManager.GetClaimsAsync(oneUser).Result;

                    foreach (Claim claim in claims)
                    {
                        oneUser.Res1 += claim.Type + "=" + claim.Value + ", ";
                    }

                    resultList.Add(oneUser);
                }
                return resultList;
            }
            catch
            {
                return resultList;
            }

        }
        /// <summary>
        /// 更新帳號
        /// </summary>
        /// <param name="user">Custom_IdentityUser to replace  </param>
        /// <returns>Result_Model</returns>\
        /// <remarks>回傳訊息: 0,更新帳號成功, 1 更新帳號出錯</remarks>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> UpdateUser(Custom_IdentityUser user)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            Result_Model result = new();
            result.errorCode = "0";
            result.message = "更新帳號成功";

            try
            {
                var v1 = await _userManager.FindByIdAsync(user.Id);

                var type = v1.GetType();
                var properties = type.GetProperties();

                var type_user = user.GetType();
                var properties_user = type_user.GetProperties();

                foreach (var p in properties)
                {
                    foreach (var puser in properties_user)
                    {
                        string name = p.Name;
                        string nameuser = puser.Name;
                        if (name == "Ugroup")
                        {
                            var allRoles = await _userManager.GetRolesAsync(v1);
                            await _userManager.RemoveFromRolesAsync(v1, allRoles);

                            InputUserDt uD = new()
                            {
                                UserName = user.UserName,
                                roles = user.Ugroup
                            };
                            var r = await AddUserRole(uD);
                            if (r.errorCode != "0")
                            {
                                throw (new Exception());
                            }
                        }
                        if (name == "Res1")
                        {
                            var allClaims = await _userManager.GetClaimsAsync(v1);
                            await _userManager.RemoveClaimsAsync(v1, allClaims);

                            InputUserDt uD = new()
                            {
                                UserName = user.UserName,
                                claims = user.Res1
                            };
                            var r = await AddUserClaim(uD);
                        }
                        if (name == nameuser)
                        {
                            p.SetValue(v1, puser.GetValue(user));
                        }
                    }
                }
                _context.Entry(v1).State = EntityState.Modified;
                await _userManager.UpdateAsync(v1);
            }
            catch
            {
                result.errorCode = "1";
                result.message = "更新帳號出錯";
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            //if (result.errorCode == "0") _trace.Index2 = "Modify Authorization";
            return result;
        }
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> UpdateUser2(string? RoleStr, string? ClaimStr, Custom_IdentityUser user_new) //20250117_David
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            result.errorCode = "0";
            result.message = "更新帳號成功...";

            try
            {
                //var user_old = await _userManager.FindByIdAsync(user.Id);
                var user_old = await _userManager.FindByNameAsync(user_new.UserName); //20250117_David
                //-----
                var type_user_old = user_old.GetType();
                var type_user_new = user_new.GetType();
                //----
                var properties_user_old = type_user_old.GetProperties();
                var properties_user_new = type_user_new.GetProperties();


                //if (!string.IsNullOrEmpty(RoleStr))
                //{
                    var allRoles = await _userManager.GetRolesAsync(user_old);


                    await _userManager.RemoveFromRolesAsync(user_old, allRoles);
                //}
                //if (!string.IsNullOrEmpty(ClaimStr))
                //{
                    var allClaims = await _userManager.GetClaimsAsync(user_old);


                    await _userManager.RemoveClaimsAsync(user_old, allClaims);
                //}

                //- Master -
                foreach (var p_user_old in properties_user_old)
                {
                    string name_user_old = p_user_old.Name;


                    foreach (var p_user_new in properties_user_new)
                    {
                        string name_user_new = p_user_new.Name;


                        if (name_user_old == name_user_new)
                        {
                            if ((name_user_old == "Uname") || (name_user_old == "Companycode")) //20250117_David
                                p_user_old.SetValue(user_old, p_user_new.GetValue(user_new));
                        }
                    }
                }

                _context.Entry(user_old).State = EntityState.Modified; //20250114_David

                await _userManager.UpdateAsync(user_old);
                //----------//----------//----------//----------//
                //- Detail -
                //-- 使用者角色 --
                if (!string.IsNullOrEmpty(RoleStr))
                {
                    //var allRoles = await _userManager.GetRolesAsync(user_old);


                    //await _userManager.RemoveFromRolesAsync(user_old, allRoles);
                    //----------//----------//----------//----------//----------//
                    InputUserDt uD = new()
                    {
                        uid = user_new.Uid, //20250117_David
                        UserName = user_new.UserName,
                        //----------
                        roles = RoleStr
                    };
                    //----------
                    //var r = await AddUserRole(uD);
                    var r = await AddUserRole2(uD); //20250117_David


                    if (r.errorCode != "0")
                        throw (new Exception());
                }
                //-- 使用者聲明 --
                if (!string.IsNullOrEmpty(ClaimStr))
                {
                    //var allClaims = await _userManager.GetClaimsAsync(user_old);


                    //await _userManager.RemoveClaimsAsync(user_old, allClaims);
                    //----------//----------//----------//----------//----------//
                    InputUserDt uD2 = new()
                    {
                        uid = user_new.Uid, //20250117_David
                        UserName = user_new.UserName,
                        //----------
                        type = "", //20250117_David
                        value = "", //20250117_David
                        //----------
                        claims = "" + ClaimStr //20250117_David
                    };
                    //----------
                    //var r2 = await AddUserClaim(uD2);
                    var r2 = await AddUserClaim2(uD2); //20250117_David
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "1";
                result.message = "系統錯誤(" + ex.Message + ")";
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            
            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";
            
            
            return result;
        }

        /// <summary>
        /// 待核可更新帳號
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        public async Task<string> UpdateUserPending(Custom_IdentityUser user)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            Add("Action", "UpdateUserPending");
            string strResult = "";
            Pending_Result_Model result = new();
            if (false)
            {
                UserQueryData userQueryData = new();
                userQueryData.UserName = user.UserName;
                var rm = await EnableLockoutAccounts(userQueryData, "30230312123000 + 08:00", null);
            }
            //if (rm.errorCode == "0")
            if (false)
            {
                result.errorCode = "0";
                result.Action = "UpdateUserPending";
                result.json = JsonConvert.SerializeObject(user);

                strResult = JsonConvert.SerializeObject(result);

                // convert strResult to radix64
                var bytes = Encoding.UTF8.GetBytes(strResult);
                var encodedString = Convert.ToBase64String(bytes);
                // convert strResult to radix64 end
                strResult = encodedString;

                List<string> ll = new List<string>() { strResult };
                _dictionary.SADD("PendingUpdateUser", ll);
                SaveTrace(int.Parse(result.errorCode), result.message);
                return strResult;
            }
            else
            {
                result.errorCode = "1"; // rm.errorCode;
                result.message = "error";
                result.Action = "UpdateUserPending";
                result.json = "";
                strResult = JsonConvert.SerializeObject(result);

                SaveTrace(int.Parse(result.errorCode), result.message);
                return "";
            }
        }

        /// <summary>
        /// 駁回待核可
        /// </summary>
        /// <param name="strPendingResult"></param>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> DiscardUpdateUserPending(string strPendingResult)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            if (false)
            {
                Pending_Result_Model pendModel = JsonConvert.DeserializeObject<Pending_Result_Model>(strPendingResult);
                Custom_IdentityUser user = JsonConvert.DeserializeObject<Custom_IdentityUser>(pendModel.json);
                UserQueryData userQueryData = new();
                userQueryData.UserName = user.UserName;
                await DisableLockoutAccounts(userQueryData);
            }


            Result_Model result = _dictionary.SREM("PendingUpdateUser", strPendingResult);
            Add("Action", "DiscardUpdateUserPending");
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 確認待核可
        /// </summary>
        /// <param name="strPendingResult"></param>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> ApproveUpdateUserPending(string strPendingResult)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            if (_dictionary.SISMEMBER("PendingUpdateUser", strPendingResult))
                return new Result_Model()
                {
                    errorCode = "1",
                    message = "不在待核可列表中"
                };

            // convert radix64 to normal
            var bytes = Convert.FromBase64String(strPendingResult);
            var decodedString = Encoding.UTF8.GetString(bytes);
            // convert radix64 to normal end


            Pending_Result_Model pendModel = JsonConvert.DeserializeObject<Pending_Result_Model>(/*strPendingResult*/decodedString);

            Custom_IdentityUser user = JsonConvert.DeserializeObject<Custom_IdentityUser>(pendModel.json);


            var result = await UpdateUser(user);
            if (result.errorCode == "0")
            {
                UserQueryData userQueryData = new();
                userQueryData.UserName = user.UserName;
                await DisableLockoutAccounts(userQueryData);

                result = _dictionary.SREM("PendingUpdateUser", strPendingResult);
            }
            Add("Action", "ApproveUpdateUserPending");
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;

        }

        /// <summary>
        /// 獲取所有待核可的更新用戶數據的請求
        /// </summary>
        /// <param name="dtRange"></param>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        public async Task<StringList_Result_Model> GetUpdatePendingUser(DateTimeRange dtRange)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            StringList_Result_Model result = new();
            //var list = _Redis.SMEMBERS("PendingUpdateUser");

            var list = _dictionary.SMEMBERS("PendingUpdateUser");
            result.strList = list;
            Add("Action", "GetUpdatePendingUser");
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 得到所有的使用者
        /// </summary>
        /// <returns>UserGridData</returns>
        /// <remarks>回傳訊息: 0,登入成功, 9 系統出錯</remarks>
        [HttpGet]
        [AllowAnonymous]
        public async Task<UserGridData> GetAllUsers()
        {
            UserGridData result = new();


            try
            {
                //IQueryable<Custom_IdentityUser> users = _userManager.Users;
                var query = _userManager.Users; //20250224_David
                //----------
                var list = query.ToList(); //20250224_David


                //foreach (Custom_IdentityUser user in users)
                foreach (Custom_IdentityUser user in list) //20250224_David
                {
                    InputUserDt userData = new()
                    {
                        UserName = user.UserName
                    };
                    //----------
                    UserDataDetail d = await GetUserData(userData);
                    //----------
                    InputUserDt userData1 = new()
                    {
                        //- Master -
                        uid = user.Uid ?? "",
                        uname = user.Uname ?? "",
                        UserName = user.UserName ?? "",
                        branch = user.Companycode ?? "",
                        //- Detail -
                        roles = d.roles,
                        claims = d.claims
                    };


                    result.rows.Add(userData1);
                }

                result.total = result.rows.Count;
            }
            catch (Exception e)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                }
            }

            SaveTrace(int.Parse(result.errorCode), result.message);


            return result;
        }

        /// <summary>
        /// 新增使用者
        /// </summary>
        /// <param name="userData">userData.roles: list of roles tobe added, separator " ", ",", ";" ; userData.claims list of claims to be added. separator ';'. The key-value of a claim is separated by ' ', or','; A claim ("branch", userData.branch) is added.</param>
        /// <returns>Result_Model</returns>
        /// <remarks> 回傳訊息:  0 建立帳號成功, 1 建立帳號失敗(NIBranch), 2 建立帳號失敗(userData.type userData.value),3 建立帳號失敗(userData.claims), 4 建立帳號失敗(userData.roles), 5 建立帳號失敗, 6 帳號已存在, 9 系統出錯，請通知管理員
        /// </remarks>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> AddUser([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            Result_Model result = new();
            result.errorCode = "0";
            result.message = "建立帳號成功";
            Custom_IdentityUser user = new()
            {
                //UserName = userData.UserName,
                //Email = "skfldsjf",
                Uname = userData.uname,
                Uid = userData.UserName,
                UserName = userData.UserName,
                Ugroup = userData.roles,
                Companycode = userData.branch,
                Udate = DateTime.Now.ToString("yyyyMMdd"),/*.ToShortDateString(),*/
                Utime = DateTime.Now.ToString("HHmmss"), // yyyyMMddHHmmss
                Ubuild = User.Identity?.Name ?? ""
            };

            ////
            ///"BCLastPassHash"
            //int passHash = userData.upass.GetHashCode();
            //var passHashString = passHash.ToString();
            //Add("BCLastPassHash", passHash.ToString());
            //var pa = await GetUserClaimValues(login.UserName, "BCLastPassHash");
            //bool br = pa.Contains(passHashString);

            //Upass = userData.upass

            try
            {
                Custom_IdentityUser? IsFindUser = await _userManager.FindByNameAsync(userData.UserName);
                if (IsFindUser == null)
                {
                    IdentityResult userResult = await _userManager.CreateAsync(user, userData.upass);
                    if (userResult.Succeeded)
                    {
                        //var addRolesResult = await AddRole(userData);

                        //IdentityResult userResultRole =  await _userManager.AddToRoleAsync(user, userData.roles);
                        //if (addRolesResult.errorCode == "0") {
                        if (null != userData.branch && "" != userData.branch)
                        {
                            Claim claim = new("NIBranch", userData.branch ?? "");
                            IdentityResult claimResult = await _userManager.AddClaimAsync(user, claim);
                            if (claimResult.Succeeded)
                            {
                                result.errorCode = "0";
                                result.message = "建立帳號成功";
                            }
                            else
                            {
                                result.errorCode = "1";
                                result.message = "建立帳號失敗, branch claim";
                                foreach (IdentityError? item in userResult.Errors)
                                {
                                    result.message += @"<br/>" + item.Code;
                                }
                                Exception e = new();
                                throw (e);
                            }
                        }

                        if (userData.type != "" && userData.value != "")
                        {
                            var rm = await AddUserClaim(userData);
                            if (rm.errorCode == "0")
                            {

                            }
                            else
                            {
                                result.errorCode = "2";
                                result.message = "建立帳號失敗, user claim type value";
                                Exception e = new();
                                throw (e);
                            }
                        }

                        if (userData.claims != "")
                        {
                            string[] claims = userData.claims.Split(';');
                            foreach (string c in claims)
                            {
                                var one = c.Split(new char[] { ':', ',', '=' });
                                Claim claimOne = new(one[0].Trim(), one[1].Trim());
                                IdentityResult claimResultOne = await _userManager.AddClaimAsync(user, claimOne);
                                if (!claimResultOne.Succeeded)
                                {
                                    result.errorCode = "3";
                                    result.message = "建立帳號失敗, user claims";
                                    Exception e = new();
                                    throw (e);
                                }
                            }
                        }
                        //////////////////////add standard user property as claim////
                        {
                            DateTimeOffset dt = DateTimeOffset.UtcNow;
                            string strTime = dt.ToString("yyyyMMddHHmmss");
                            Claim claimOne = new("CreatedTime", strTime);
                            IdentityResult claimResultOne = await _userManager.AddClaimAsync(user, claimOne);
                            claimOne = new("Status", "Pending");
                            claimResultOne = await _userManager.AddClaimAsync(user, claimOne);
                            claimOne = new("ApprovePath", "a1");
                            claimResultOne = await _userManager.AddClaimAsync(user, claimOne);
                        }
                        //////////////////////add standard user property as claim end////

                        if (userData.roles != "" && userData.roles != null)
                        {
                            var addRolesResult = await _AddUserRole(userData);
                            if (addRolesResult.errorCode != "0")
                            {
                                result.errorCode = "4";
                                result.message = "建立帳號失敗, AddRoles";
                                Exception e = new();
                                throw (e);
                            }
                        }



                        //else
                        //{
                        //    result.errorCode = "4";
                        //    result.message = "建立帳號失敗, branch claim";
                        //    foreach (IdentityError? item in userResult.Errors)
                        //    {
                        //        result.message += @"<br/>" + item.Code;
                        //    }
                        //}
                        //else
                        //{
                        //    result.errorCode = "2";
                        //    result.message = "建立帳號失敗, role";
                        //    foreach (IdentityError? item in userResult.Errors)
                        //    {
                        //        result.message += @"<br/>" + item.Code;
                        //    }
                        //}
                    }
                    else
                    {
                        result.errorCode = "5";
                        result.message = "建立帳號失敗 CreateAsync";
                        foreach (IdentityError? item in userResult.Errors)
                        {
                            result.message += @"<br/>" + item.Code;
                        }
                        Exception e = new();
                        throw (e);
                    }
                }
                else
                {
                    result.errorCode = "6";
                    result.message = "帳號已存在";
                    Exception e = new();
                    throw (e);
                }

                //Add("errorCode", result.errorCode);
                //Add("errorMessage", result.message);

                //return result;
            }
            catch (Exception ex)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯，請通知管理員";
                }
                //_logger.Error(ex);
                await _userManager.DeleteAsync(user);

                //Add("errorCode", result.errorCode);
                //Add("errorMessage", result.message);
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            // if (result.errorCode == "0") _trace.Index2 = "Modify Authorization";
            return result;
        }
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> AddUser2([FromBody] InputUserDt userData) //20250117_David
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Custom_IdentityUser user = new()
            {
                //Email = "skfldsjf",
                Uname = userData.uname,
                Uid = userData.UserName,
                UserName = userData.UserName,
                Ugroup = userData.roles,
                Companycode = userData.branch,
                Udate = DateTime.Now.ToString("yyyyMMdd"),/*.ToShortDateString(),*/
                Utime = DateTime.Now.ToString("HHmmss"), // yyyyMMddHHmmss
                Ubuild = User.Identity?.Name ?? ""
            };
            //----------//----------//----------//----------//
            Result_Model result = new();


            result.errorCode = "0";
            result.message = "新增帳號成功...";

            try
            {
                Custom_IdentityUser? IsFindUser = await _userManager.FindByNameAsync(userData.UserName);


                if (IsFindUser == null)
                {
                    IdentityResult userResult = await _userManager.CreateAsync(user, userData.upass);


                    if (userResult.Succeeded)
                    {
                        if ((userData.branch != null) && (userData.branch != ""))
                        {
                            Claim claim = new("NIBranch", userData.branch ?? "");
                            //----------
                            IdentityResult claimResult = await _userManager.AddClaimAsync(user, claim);


                            if (claimResult.Succeeded)
                            {
                                /*
                                result.errorCode = "0";
                                result.message = "新增帳號成功...";

                                //throw (new Exception()); //20250114_David
                                 */
                            }
                            else
                            {
                                result.errorCode = "1";
                                result.message = "新增帳號失敗：";
                                foreach (IdentityError? item in userResult.Errors)
                                    result.message += @"<br/>" + item.Code;
                                result.message += "...";

                                //throw (new Exception()); //20250114_David
                            }
                        }
                        //----------
                        if ((userData.type != "") && (userData.value != ""))
                        {
                            var rm = await AddUserClaim(userData);


                            if (rm.errorCode == "0")
                            {
                                /*
                                result.errorCode = "0";
                                result.message = "新增帳號成功...";

                                //throw (new Exception()); //20250114_David
                                 */
                            }
                            else
                            {
                                result.errorCode = "2";
                                result.message = "新增帳號失敗：user claim type value...";

                                //throw (new Exception()); //20250114_David
                            }
                        }
                        if (userData.claims != "")
                        {
                            string[] claims = userData.claims.Split(';');


                            foreach (string c in claims)
                            {
                                var one = c.Split(new char[] { ':', ',', '=' });
                                //----------
                                Claim claimOne = new(one[0].Trim(), one[1].Trim());
                                //----------
                                IdentityResult claimResultOne = await _userManager.AddClaimAsync(user, claimOne);


                                if (claimResultOne.Succeeded)
                                {
                                    /*
                                    result.errorCode = "0";
                                    result.message = "新增帳號成功...";

                                    //throw (new Exception()); //20250114_David
                                     */
                                }
                                else
                                {
                                    result.errorCode = "3";
                                    result.message = "新增帳號失敗：user claims...";

                                    //throw (new Exception()); //20250114_David
                                }
                            }
                        }
                        //////////////////////add standard user property as claim////
                        {
                            DateTimeOffset dt = DateTimeOffset.UtcNow;
                            //-----
                            string strTime = dt.ToString("yyyyMMddHHmmss");
                            //----------
                            Claim claimOne = new("CreatedTime", strTime);
                            //----------
                            IdentityResult claimResultOne = await _userManager.AddClaimAsync(user, claimOne);


                            claimOne = new("Status", "Pending");
                            claimResultOne = await _userManager.AddClaimAsync(user, claimOne);

                            claimOne = new("ApprovePath", "a1");
                            claimResultOne = await _userManager.AddClaimAsync(user, claimOne);
                        }
                        //////////////////////add standard user property as claim end////
                        if ((userData.roles != "") && (userData.roles != null))
                        {
                            //var addRolesResult = await _AddUserRole(userData);
                            var addRolesResult = await _AddUserRole2(userData); //20250117_David

                            
                            if (addRolesResult.errorCode == "0")
                            {
                                /*
                                result.errorCode = "0";
                                result.message = "新增帳號成功...";

                                //throw (new Exception()); //20250114_David
                                */
                            }
                            else
                            if (addRolesResult.errorCode != "0")
                            {
                                result.errorCode = "4";
                                result.message = "新增帳號失敗：AddRoles...";

                                //throw (new Exception()); //20250114_David
                            }
                        }
                    }
                    else
                    {
                        result.errorCode = "5";
                        result.message = "新增帳號失敗：";
                        foreach (IdentityError? item in userResult.Errors)
                            result.message += @"<br/>" + item.Code;
                        result.message += "...";

                        //throw (new Exception()); //20250114_David
                    }
                }
                else
                {
                    result.errorCode = "6";
                    result.message = "資料錯誤(該使用者資料已存在)";

                    //throw (new Exception()); //20250114_David
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    result.message = "系統錯誤(" + ex.Message + ")";
                //}

                //_logger.Error(ex);

                await _userManager.DeleteAsync(user);
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            // if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";
            
            
            return result;
        }

        public string[] listAction = { "AddUser", "AddUserClaim", "AddRoleClaim", "DeleteUser", "EditUserPass", "RemoveUserClaim", " RemoveRoleClaim", "RemoveUserRole" };
        /// <summary>
        /// Action待核可
        /// </summary>
        /// <param name="nMode">0:AddUser 1.AddUserClaim 2. AddRoleClaim 3:DeleteUser 4: EditUserPass 5. RemoveUserClaim 6: RemoveRoleClaim 7. RemoveUserRole </param>
        /// <returns></returns>
        /// <remarks>ActionPending(經辦) -- GetActionPending(主管) -- ApproveActionPending or DiscardActionPendingGetActionPending(主管)</remarks>
        [HttpPost]
        [Trace]
        public async Task<string> ActionPending([FromBody] InputUserDt userData, long nMode)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            string strResult = "";

            Pending_Result_Model result = new();
            result.errorCode = "0";
            result.Action = listAction[nMode]; //"AddUserPending";
            result.json = JsonConvert.SerializeObject(userData);
            /////////////////////////////////////////////////////////////////
            JObject jObject = Newtonsoft.Json.JsonConvert.DeserializeObject(result.json) as JObject;
            // Update a string value:
            JToken jToken = jObject.SelectToken("UserName");
            jToken.Replace("myNewPassword123");
            // Get an indented/formatted string:
            string updatedJsonString = jObject.ToString();

            JObject root = JObject.Parse(result.json); // parse as JObject
                                                       //foreach (JObject root in objects)
            {
                foreach (KeyValuePair<String, JToken> app in root)
                {
                    var appName = app.Key;
                    var value = app.Value;
                }
            }
            ////////////////////////////////////////////////////////////////////



            strResult = JsonConvert.SerializeObject(result);
            // convert strResult to radix64
            var bytes = Encoding.UTF8.GetBytes(strResult);
            var encodedString = Convert.ToBase64String(bytes);
            // convert strResult to radix64 end
            strResult = encodedString;

            List<string> ll = new List<string>() { strResult };
            var rr = await _dictionary.SADD("Pending" + listAction[nMode], ll);

            Add("Action", listAction[nMode]);
            if (rr.errorCode == "0")
            {
                SaveTrace(int.Parse(result.errorCode), result.message);
                return strResult;
            }
            else
            {
                result.errorCode = "1";
                result.message = "error";
                result.Action = listAction[nMode];  // "AddUserPending";
                result.json = "";
                strResult = JsonConvert.SerializeObject(result);
                SaveTrace(int.Parse(result.errorCode), result.message);
                return "";
            }
        }

        /// <summary>
        /// 確認待核可Action
        /// </summary>
        /// <param name="strPendingResult"></param>
        /// <param name="nMode">0:AddUser 1.AddUserClaim 2. AddRoleClaim 3:DeleteUser 4: EditUserPass 5. RemoveUserClaim 6: RemoveRoleClaim 7. RemoveUserRole </param>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> ApproveActionPending([FromBody] string strPendingResult, long nMode)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            if (_dictionary.SISMEMBER("Pending" + listAction[nMode], strPendingResult))
                return new Result_Model()
                {
                    errorCode = "1",
                    message = "不在待核可列表中"
                };

            // convert radix64 to normal
            var bytes = Convert.FromBase64String(strPendingResult);
            var decodedString = Encoding.UTF8.GetString(bytes);
            // convert radix64 to normal end

            Pending_Result_Model pendModel = JsonConvert.DeserializeObject<Pending_Result_Model>(/*strPendingResult*/decodedString);

            InputUserDt inputuser = JsonConvert.DeserializeObject<InputUserDt>(pendModel.json);


            var result = await AddUser(inputuser);
            if (result.errorCode == "0")
            {
                result = _dictionary.SREM("Pending" + listAction[nMode], strPendingResult);
            }
            Add("Action", listAction[nMode]);
            SaveTrace(int.Parse(result.errorCode), result.message);

            return result;

        }
        /// <summary>
        /// 獲取所有待核可的Action待用戶數據的請求
        /// </summary>
        /// <param name="dtRange"></param>
        /// <param name="nMode">0:AddUser 1.AddUserClaim 2. AddRoleClaim 3:DeleteUser 4: EditUserPass 5. RemoveUserClaim 6: RemoveRoleClaim 7. RemoveUserRole </param>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        public async Task<StringList_Result_Model> GetActionPending(DateTimeRange dtRange, long nMode)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            StringList_Result_Model result = new();
            //var list = _Redis.SMEMBERS("PendingUpdateUser");

            var list = _dictionary.SMEMBERS("Pending" + listAction[nMode]);
            result.strList = list;
            Add("Action", listAction[nMode]);
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 駁回新增待核可
        /// </summary>
        /// <param name="strPendingResult"></param>
        /// <returns></returns>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> DiscardActionPending([FromBody] string strPendingResult, long nMode)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //bool b = _Redis.SREM("PendingUpdateUser", strPendingResult);


            Result_Model result = _dictionary.SREM("Pending" + listAction[nMode], strPendingResult);
            Add("Action", listAction[nMode]);
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 取得使用者角色聲明等等的詳細資料
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.UserName is required.</param>
        /// <returns>UserDataDetail</returns>
        /// <remarks>回傳訊息:  0 找到此使用者成功, 1 找使用者錯誤 2 找不到此使用者</remarks>
        [HttpPost]
        public async Task<UserDataDetail> GetUserData([FromBody] InputUserDt userData)
        {
            UserDataDetail result = new();
            try
            {

                Custom_IdentityUser? user;

                var login_claims = User?.Claims;

                string? LoginUserName = User?.Identity.Name;
                if (userData.UserName == "") user = await _userManager.FindByNameAsync(LoginUserName);
                else user = await _userManager.FindByNameAsync(userData.UserName);

                if (user == null)
                {
                    result.errorCode = "2";
                    result.message = "找不到此使用者";
                    throw (new Exception());
                }
                else
                {
                    result.uid = user.Uid;
                    result.UserName = user.UserName ?? "";
                    IList<string> roles = await _userManager.GetRolesAsync(user);
                    foreach (string role in roles)
                    {
                        result.roles += role.ToString() + ",";
                    }
                    if (roles.Count > 0) result.roles = result.roles.Substring(0, result.roles.Length - 1);

                    //IList<Claim>? claims;
                    var claims = login_claims;
                    if (userData.UserName == "" || userData.UserName == LoginUserName) claims = login_claims;
                    else claims = await _userManager.GetClaimsAsync(user);

                    foreach (Claim claim in claims)
                    {
                        result.claims += claim.Type + "=" + claim.Value + ", ";
                    }

                    foreach (string role in roles)
                    {
                        var roleId = await _roleManager.FindByNameAsync(role);
                        var listclaims = await _roleManager.GetClaimsAsync(roleId);
                        foreach (var claim in listclaims)
                        {
                            result.claims += claim.Type + "=" + claim.Value + ", ";
                        }
                    }


                    if (claims.Count() > 0) result.claims = result.claims.Substring(0, result.claims.Length - 2);

                    result.errorCode = "0";
                    result.message = "找到此使用者";
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "1";
                result.message = "找使用者錯誤";
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        private async Task<UserDataDetail> GetUserData0(UserManager<Custom_IdentityUser> _userManager,  InputUserDt userData)
        {
            UserDataDetail result = new();
            try
            {

                Custom_IdentityUser? user;

                var login_claims = User?.Claims;

                string? LoginUserName = User?.Identity.Name;
                if (userData.UserName == "") user = await _userManager.FindByNameAsync(LoginUserName);
                else user = await _userManager.FindByNameAsync(userData.UserName);

                if (user == null)
                {
                    result.errorCode = "2";
                    result.message = "找不到此使用者";
                    throw (new Exception());
                }
                else
                {
                    result.uid = user.Uid;
                    result.UserName = user.UserName ?? "";
                    IList<string> roles = await _userManager.GetRolesAsync(user);
                    foreach (string role in roles)
                    {
                        result.roles += role.ToString() + ",";
                    }
                    if (roles.Count > 0) result.roles = result.roles.Substring(0, result.roles.Length - 1);

                    //IList<Claim>? claims;
                    var claims = login_claims;
                    if (userData.UserName == "" || userData.UserName == LoginUserName) claims = login_claims;
                    else claims = await _userManager.GetClaimsAsync(user);

                    foreach (Claim claim in claims)
                    {
                        result.claims += claim.Type + "=" + claim.Value + ", ";
                    }

                    foreach (string role in roles)
                    {
                        var roleId = await _roleManager.FindByNameAsync(role);
                        var listclaims = await _roleManager.GetClaimsAsync(roleId);
                        foreach (var claim in listclaims)
                        {
                            result.claims += claim.Type + "=" + claim.Value + ", ";
                        }
                    }


                    if (claims.Count() > 0) result.claims = result.claims.Substring(0, result.claims.Length - 2);

                    result.errorCode = "0";
                    result.message = "找到此使用者";
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "1";
                result.message = "找使用者錯誤";
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }


        /// <summary>
        /// 刪除一個使用者
        /// </summary>
        /// <param name="userData">InputUserDt,only userData.UserName is required</param>
        /// <returns>Result_Model</returns>
        ///<remarks>回傳訊息:  0 刪除使用者成功, 1 刪除使用者失敗, 9 系統出錯</remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> DeleteUser([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();
            
            
            try
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(userData.UserName);
                
                
                if (AddUserRole == null)
                {
                    result.errorCode = "2";
                    //result.message = "失敗, 使用者不存在";
                    result.message = "資料錯誤(該使用者資料不存在)"; //20240117_David

                    //throw (new Exception()); //20250114_David
                }
                else
                {
	                IdentityResult deleteResult = await _userManager.DeleteAsync(user);
	                
	                
	                if (deleteResult.Succeeded)
	                {
	                    result.errorCode = "0";
	                    //result.message = @"刪除" + userData.UserName + "使用者成功";
                        result.message = @"刪除使用者 " + userData.UserName + " 成功..."; //20240117_David

                        //throw (new Exception()); //20250114_David
	                }
	                else
	                {
	                    result.errorCode = "1";
	                    //result.message = @"刪除" + userData.UserName + "使用者失敗";
                        result.message = @"刪除使用者 " + userData.UserName + " 失敗："; //20240117_David
                        foreach (IdentityError? item in deleteResult.Errors)
                            result.message += " " + item.Code;
                        result.message += "..."; //20240117_David

                        //throw (new Exception()); //20250114_David
	                }
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    //result.message = "系統出錯"; ;
                    result.message = "系統錯誤(" + ex.Message + ")"; //20240117_David
                //}
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";


            return result;
        }
        private async Task<Result_Model> _AddUserRole([FromBody] InputUserDt userData)
        {
            Result_Model result = new();
            try
            {
                Custom_IdentityUser user = await _userManager.FindByNameAsync(userData.UserName);
                if (user != null)
                {
                    char[] separators = { ';', ',', ' ' };
                    string[] roleArray = userData.roles.Split(separators);
                    IdentityResult userResult = new();
                    foreach (var role in roleArray)
                    {
                        bool permit = await SectionPermit("AddRoles", role);
                        if (permit == false)
                        {
                            result.errorCode = "4";
                            result.message = $"新增角色{role}失敗,權限不足";
                            Exception ex = new();
                            throw (ex);
                        }

                        bool roleExist = await _roleManager.RoleExistsAsync(role);
                        if (roleExist)
                        {
                            userResult = await _userManager.AddToRoleAsync(user, role);

                            if (userResult.Succeeded)
                            {
                                result.errorCode = "0";
                                result.message = "新增Role成功";
                            }
                            else
                            {
                                result.errorCode = "1";
                                result.message = "新增Role失敗";
                                foreach (IdentityError? item in userResult.Errors)
                                {
                                    result.message += @"<br/>" + item.Code;
                                }

                                Exception ex = new();
                                throw (ex);
                            }
                        }
                        else
                        {
                            result.errorCode = "2";
                            result.message = "Role不存在, 新增失敗";
                            Exception ex = new();
                            throw (ex);
                        }
                    }
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "帳號不存在";
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "系統出錯，請通知管理員";
                _logger.Error(ex);

            }

            return result;
        }
        [AllowAnonymous]
        private async Task<Result_Model> _AddUserRole2([FromBody] InputUserDt userData) //20250117_David
        {
            Result_Model result = new();


            try
            {
                Custom_IdentityUser user = await _userManager.FindByNameAsync(userData.UserName);


                if (user != null)
                {
                    char[] separators = { ';', ',', ' ' };
                    //----------
                    string[] roleArray = userData.roles.Split(separators);
                    //----------
                    IdentityResult userResult = new();


                    foreach (var role in roleArray)
                    {
                        bool permit = await SectionPermit("AddRoles", role);


                        if (permit == false)
                        {
                            result.errorCode = "4";
                            result.message = "其他錯誤(權限不足)";

                            //throw (new Exception()); //20250114_David
                        }
                        else
                        {
                            bool roleExist = await _roleManager.RoleExistsAsync(role);


                            if (roleExist)
                            {
                                userResult = await _userManager.AddToRoleAsync(user, role);

                                if (userResult.Succeeded)
                                {
                                    result.errorCode = "0";
                                    result.message = "新增角色成功...";

                                    //throw (new Exception()); //20250114_David
                                }
                                else
                                {
                                    result.errorCode = "1";
                                    result.message = "新增角色失敗：";
                                    foreach (IdentityError? item in userResult.Errors)
                                        result.message += @"<br/>" + item.Code;

                                    //throw (new Exception()); //20250114_David
                                }
                            }
                            else
                            {
                                result.errorCode = "2";
                                result.message = "資料錯誤(該角色資料不存在)";

                                //throw (new Exception()); //20250114_David
                            }
                        }
                    }
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "資料錯誤(該帳號資料不存在)";

                    //throw (new Exception()); //20250114_David
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "系統錯誤(" + ex.Message + ")";

                _logger.Error(ex);
            }


            return result;
        }
        /// <summary>
        /// 變更使用者密碼
        /// </summary>
        /// <param name="userData">InputUserDt,only userData.UserName, userData.upass, 新密碼, are required</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息: 0 變更密碼成功 1 變更密碼失敗, 2 帳號不存在, 3 密碼重複, 4 新增Claim BCLastPassHash失敗, 9 系統出錯</remarks>
        [HttpPost]
        [Trace]
        [AllowAnonymous]
        public async Task<Result_Model> EditUserPass([FromBody] InputUserDt userData)
        {
            Result_Model result = new();
            try
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(userData.UserName);
                if (user != null)
                {
                    //await _userManager.RemovePasswordAsync(user);
                    //IdentityResult userResult = await _userManager.AddPasswordAsync(user, userData.upass);

                    // check if the new password not used before
                    MySetting mySetting = new();

                    var v3 = mySetting.MapAccountLockout?.First(e => e.Key == "NIRepeatPasswordAllowed").Value;
                    if (v3 == "false")
                    {
                        var usrHashNow = user.PasswordHash;
                        PasswordHasher<Custom_IdentityUser> pd = new();
                        var claims = _userManager.GetClaimsAsync(user).Result;
                        foreach (var claim in claims)
                        {
                            if (claim.Type == "BCLastPassHash")
                            {
                                PasswordVerificationResult pr = pd.VerifyHashedPassword(user, claim.Type, userData.upass);
                                var b = PasswordVerificationResult.Success == pr;
                                if (b)
                                {
                                    result.errorCode = "3";
                                    result.message = "密碼重複";
                                    Exception ex = new();
                                    throw (ex);
                                }
                            }
                        }

                        // add claim BCLastPassHash
                        {
                            Claim claim = new("BCLastPassHash", usrHashNow ?? "");
                            IdentityResult claimResult = await _userManager.AddClaimAsync(user, claim);
                            if (!claimResult.Succeeded)
                            {
                                result.errorCode = "4";
                                result.message = "新增Claim BCLastPassHash失敗";
                                foreach (IdentityError? item in claimResult.Errors)
                                {
                                    result.message += @"<br/>" + item.Code;
                                }
                                Exception ex = new();
                                throw (ex);
                            }
                        }

                    }
                    //

                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var userResult = await _userManager.ResetPasswordAsync(user, token, userData.upass);

                    if (userResult.Succeeded)
                    {
                        result.errorCode = "0";
                        result.message = "變更密碼成功";
                    }
                    else
                    {
                        result.errorCode = "1";
                        result.message = "變更密碼失敗";
                        foreach (IdentityError? item in userResult.Errors)
                        {
                            result.message += @"<br/>" + item.Code;
                        }
                        Exception ex = new();
                        throw (ex);
                    }
                }
                else
                {
                    result.errorCode = "2";
                    result.message = "帳號不存在";
                    Exception ex = new();
                    throw (ex);
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "系統出錯";
                _logger.Error(ex);
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            if (result.errorCode == "0") _trace.Index2 = "Modify Authorization";
            return result;
        }
        #endregion

        #region RoleManager
        /// <summary>
        /// 取得所有的角色
        /// </summary>
        /// <returns>角色序列 Listof ComboboxData</returns>
        [HttpGet]
        [AllowAnonymous]
        [Trace]
        public List<ComboboxData> GetRoles()
        {
            //IQueryable<IdentityRole> roles = _roleManager.Roles;
            var query = _roleManager.Roles; //20250224_David
            //----------
            var list = query.ToList(); //20250224_David
            //----------
            List<ComboboxData> result = new();

            
            //foreach (IdentityRole role in roles)
            foreach (IdentityRole role in list) //20250224_David
            {
                var description = _dictionary.HGET("RoleDescription", role.Name).Result;
                //----------
                ComboboxData combo = new()
                {
                    value = role.Name ?? "",
                    //text = role.Name ?? "",
                    text = description ?? "",
                    selected = false
                };


                result.Add(combo);
            }
            if (result.Count > 0)
                result[0].selected = true;


            return result;
        }

        /// <summary>
        /// 取得使用者的角色
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.UserName is required.</param>
        /// <returns></returns>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<List<string>> GetUserRoles([FromBody] InputUserDt userData)
        {
            List<string> strList = new List<string>();
            //----------
            Custom_IdentityUser? user;
            //----------
            string? LoginUserName = User?.Identity.Name;


            if (userData.UserName == "")
                user = await _userManager.FindByNameAsync(LoginUserName);
            else
                user = await _userManager.FindByNameAsync(userData.UserName);
            //----------//----------//----------//----------//----------//
            var v = await _userManager.GetRolesAsync(user);


            strList = v.ToList();


            return strList;
        }
        /// <summary>
        /// 取得使用者的角色描述
        /// </summary>
        /// <param name="userData"></param>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public async Task<List<ComboboxData>> GetDetailedUserRoles([FromBody] InputUserDt userData)
        {
            List<ComboboxData> outList = new List<ComboboxData>();
            //----------
            Custom_IdentityUser? user;
            //----------
            string? LoginUserName = User?.Identity.Name;


            if (userData.UserName == "")
                user = await _userManager.FindByNameAsync(LoginUserName);
            else
                user = await _userManager.FindByNameAsync(userData.UserName);
            //----------//----------//----------//----------//----------//
            var v = await _userManager.GetRolesAsync(user);
            //----------
            var strList = v.ToList();


            foreach (string str in strList)
            {
                var description = _dictionary.HGET("RoleDescription", str).Result;
                //----------
                ComboboxData combo = new()
                {
                    value = str ?? "",
                    text = description ?? "",
                    selected = false
                };


                outList.Add(combo);
            }


            return outList;
        }
        //----------//----------//----------//----------//
        /// <summary>
        /// 增加一個新的角色, separators = { ';', ',', ' ' }
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.roles is required.</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息: 0 成功, 1 新增角色失敗 2 新增角色失敗,權限不足, 9 系統出錯 </remarks>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> AddRole([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            try
            {
                char[] separators = { ';', ',', ' ' };
                //----------
                string[] roleArray = userData.roles.Split(separators);
                string[] roleDescriotionArray = userData.claims.Split(separators);
                //----------
                int nCount = 0;


                foreach (var role in roleArray)
                {
                    bool permit = await SectionPermit("AddRoles", role);


                    if (permit == false)
                    {
                        result.errorCode = "2";
                        //result.message = $"新增角色{role}失敗，權限不足";
                        result.message = "其他錯誤(權限不足)"; //20250117_David

                        //throw (new Exception()); //20250114_David
                    }
                    else
                    {
                        bool roleExist = await _roleManager.RoleExistsAsync(role);


                        if (roleExist == false)
                        {
                            IdentityResult roleResult = await _roleManager.CreateAsync(new IdentityRole
                                {
                                    Name = role,
                                    NormalizedName = role
                                }
                            );


                            if (roleResult.Succeeded)
                            {
                                result.errorCode = "0";
                                //result.message = "新增角色成功";
                                result.message = "新增角色成功..."; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                            else
                            {
                                result.errorCode = "1";
                                //result.message = $"新增角色{role}失敗";
                                result.message = "新增角色失敗："; //20250117_David
                                foreach (IdentityError? item in roleResult.Errors)
                                    result.message += @"<br/>" + item.Code;
                                result.message += "..."; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    //result.message = "系統出錯";
                    result.message = "系統錯誤(" + ex.Message + ")"; //20250117_David
                //}

                _logger.Error(ex);
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            if (result.errorCode == "0")
                _trace.Index2 = "Modify Authorization";

            
            return result;
        }

        /// <summary>
        /// 為使用者增加角色
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.uid is required. userData.roles: list of roles to add</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息:  0 新增角色成功, 1 新增角色失敗 2 角色不存在, 新增失敗, 3 帳號不存在</remarks>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> AddUserRole([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            try
            {
                Custom_IdentityUser user = await _userManager.FindByNameAsync(userData.uid);


                if (user != null)
                {
                    char[] separators = { ';', ',', ' ' };
                    //----------
                    string[] roleArray = userData.roles.Split(separators);
                    string[] normalizedRoleArray = userData.claims.Split(separators);
                    //----------
                    IdentityResult userResult = new();
                    //----------
                    int nCount = 0;


                    foreach (var role in roleArray)
                    {
                        bool roleExist = await _roleManager.RoleExistsAsync(role);


                        if (roleExist)
                        {
                            userResult = await _userManager.AddToRoleAsync(user, role);

                            if (userResult.Succeeded)
                            {
                                result.errorCode = "0";
                                result.message = "新增角色成功";
                            }
                            else
                            {
                                result.errorCode = "1";
                                result.message = "新增角色失敗";

                                foreach (IdentityError? item in userResult.Errors)
                                    result.message += @"<br/>" + item.Code;
                                //----------//----------//----------//----------//----------//
                                //Exception ex = new();


                                //throw (ex);
                            }
                        }
                        else
                        {
                            result.errorCode = "2";
                            result.message = "角色不存在，新增失敗";
                            //----------//----------//----------//----------//----------//
                            Exception ex = new();


                            throw (ex);
                        }
                    }
                }
                else
                {
                    result.errorCode = "3";
                    result.message = "帳號不存在";
                    //----------//----------//----------//----------//----------//
                    Exception ex = new();


                    throw (ex);
                }
            }
            catch (Exception ex)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                }

                _logger.Error(ex);
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";
            
            
            return result;
        }
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> AddUserRole2([FromBody] InputUserDt userData) //20250117_David
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            result.errorCode = "0";
            result.message = "新增角色成功...";

            try
            {
                //Custom_IdentityUser user = await _userManager.FindByNameAsync(userData.uid);
                Custom_IdentityUser user = await _userManager.FindByNameAsync(userData.UserName); //20250117_David


                if (user != null)
                {
                    bool flag = false; //20250117_David


                    if (!string.IsNullOrEmpty(userData.roles)) //20250117_David
                    {
                        if (!string.IsNullOrEmpty(userData.roles.Trim()))
                            flag = true;
                    }

                    //if (userData.roles != "")
                    if (flag) //20250117_David
                    {
                        char[] separators = { ';', ',', ' ' };
                        //----------
                        string[] roleArray = userData.roles.Split(separators);


                        foreach (var role in roleArray)
                        {
                            bool roleExist = await _roleManager.RoleExistsAsync(role);


                            if (roleExist)
                            {
                                IdentityResult userResult = await _userManager.AddToRoleAsync(user, role);


                                if (!userResult.Succeeded)
                                {
                                    result.errorCode = "1";
                                    result.message = "新增角色失敗：";
                                    foreach (IdentityError? item in userResult.Errors)
                                        result.message += @"<br/>" + item.Code;
                                    result.message += "...";

                                    //throw (new Exception()); //20250114_David
                                }
                            }
                            else
                            {
                                result.errorCode = "2";
                                result.message = "資料錯誤(該角色資料不存在)";

                                //throw (new Exception()); //20250114_David
                            }
                        }
                    }
                }
                else
                {
                    result.errorCode = "3";
                    result.message = "資料錯誤(該使用者資料不存在)";

                    //throw (new Exception()); //20250114_David
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    result.message = "系統錯誤(" + ex.Message + ")";
                //}

                _logger.Error(ex);
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";
            
            
            return result;
        }
        //----------//----------//----------//----------//
        /// <summary>
        /// 刪除一個角色
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.roles is required.</param>
        /// <returns></returns>
        /// <remarks>回傳訊息: 0 成功, 1 刪除角色失敗 2 刪除角色失敗,權限不足, 9 系統出錯  </remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> DeleteRole([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();
            //----------
            string[] systemroles = new string[3] { "user", "uu", "super" };


            if (systemroles.Contains(userData.roles.ToLower()))
            {
                result.errorCode = "5";
                //result.message = string.Format(@"{0}是系統用角色，不能刪除", userData.roles);
                result.message = string.Format(@"其他錯誤({0}是系統用角色，不能刪除)", userData.roles); //20250117_David

                SaveTrace(int.Parse(result.errorCode), result.message);


                return result;
            }
            else
            {
                try
                {
                    string[] roleList = userData.roles.Split(new char[] { ';', ',', ' ' });


                    foreach (var roleOne in roleList)
                    {
                        bool permit = await SectionPermit("DeleteRoles", roleOne);


                        if (permit == false)
                        {
                            result.errorCode = "2";
                            //result.message = $"刪除角色{roleOne}失敗，權限不足";
                            result.message = "其他錯誤(使用者權限不足)"; //20250117_David

                            //throw (new Exception()); //20250114_David
                        }
                        else
                        {
                            IdentityRole? role = await _roleManager.FindByNameAsync(roleOne);


                            if (role != null)
                            {
                                IdentityResult roleResult = await _roleManager.DeleteAsync(role);


                                if (roleResult.Succeeded)
                                {
                                    result.errorCode = "0";
                                    //result.message = "刪除角色成功";
                                    result.message = "刪除角色成功..."; //20250117_David
                                }
                                else
                                {
                                    result.errorCode = "1";
                                    //result.message = "刪除角色失敗";
                                    result.message = "刪除角色失敗："; //20250117_David
                                    foreach (var item in roleResult.Errors)
                                        result.message += @"<br/>" + item.Code;
                                    result.message += "..."; //20250117_David

                                    //throw (new Exception()); //20250114_David
                                }
                            }
                            else
                            {
                                result.errorCode = "1";
                                //result.message = "角色不存在";
                                result.message = "資料錯誤(該角色資料不存在)"; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                        }
                    }

                }
                catch (Exception ex)
                {
                    //if (result.errorCode == "0")
                    //{
                        result.errorCode = "9";
                        //result.message = "系統出錯";
                        result.message = "系統錯誤(" + ex.Message + ")"; //20250117_David
                    //}

                    _logger.Error(ex);
                }
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";


            return result;
        }

        /// <summary>
        /// 取消使用者的某一角色
        /// </summary>
        /// <param name="userData">InputUserDt,only userData.UserName is required. userData.roles is the roles to be removed</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息:  0 移除角色成功, 1 角色最少要一個, 2 移除角色失敗, 3 帳號不存在 4 刪除角色失敗,權限不足 9 系統出錯</remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> RemoveUserRole([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            try
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(userData.UserName);


                if (user != null)
                {
                    IList<string> userRoles = await _userManager.GetRolesAsync(user);


                    if (userRoles.Count == 0)
                    {
                        result.errorCode = "1";
                        //result.message = "角色最少要一個";
                        result.message = "輸入錯誤(欲刪除角色最少要 1 個)"; //20250117_David

                        //throw (new Exception()); //20250414_David
                    }
                    else
                    {
                        foreach (var r in userRoles)
                        {
                            bool permit = await SectionPermit("DeleteRoles", r);


                            if (permit == false)
                            {
                                result.errorCode = "4";
                                //result.message = $"刪除角色{r}失敗，權限不足";
                                result.message = "其他錯誤(使用者權限不足)"; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                            else
                            {
                                if (userData.roles.Contains(r))
                                {
                                    IdentityResult userResult = await _userManager.RemoveFromRoleAsync(user, r);


                                    if (userResult.Succeeded)
                                    {
                                        result.errorCode = "0";
                                        //result.message = "移除角色成功";
                                        result.message = "刪除角色成功..."; //20250117_David

                                        //throw (new Exception()); //20250114_David
                                    }
                                    else
                                    {
                                        result.errorCode = "2";
                                        //result.message = $"移除角色{r}失敗";
                                        result.message = "刪除角色失敗："; //20250117_David
                                        foreach (IdentityError? item in userResult.Errors)
                                            result.message += @"<br/>" + item.Code;
                                        result.message += "..."; //20250117_David

                                        //throw (new Exception()); //20250114_David
                                    }
                                }
                            }
                        }
                    }
                }
                else
                {
                    result.errorCode = "3";
                    //result.message = "帳號不存在";
                    result.message = "資料錯誤(該使用者資料不存在)"; //20250117_David

                    //throw (new Exception()); //20250114_David
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    //result.message = "系統出錯";
                    result.message = "系統錯誤(" + ex.Message + ")"; //20250117_David
                //}

                _logger.Error(ex);
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            if (result.errorCode == "0")
                _trace.Index2 = "Modify Authorization";
            
            
            return result;
        }
        #endregion RoleManager

        #region ClaimManager
        /// <summary>
        /// 獲得可用聲明的類型
        /// </summary>
        /// <returns>List of ComboboxData</returns>
        [HttpGet]
        [Trace]
        public List<ComboboxData> GetClaimTypes()
        {
            string[] NewClaimTypes = new string[] { "BCLastSignedInDate", "BCLastModifyDate", "BCLastPassHash" };
            //----------
            FieldInfo[] fields = typeof(ClaimTypes).GetFields();
            //----------
            List<ComboboxData> result = new();


            foreach (string item in NewClaimTypes)
            {
                ComboboxData comboboxData = new()
                {
                    text = item,
                    value = item,
                    selected = false
                };


                result.Add(comboboxData);
            }
            foreach (FieldInfo? item in fields.OrderBy(x => x.Name).ToList())
            {
                ComboboxData comboboxData = new()
                {
                    text = item.Name,
                    value = item.Name,
                    selected = false
                };


                result.Add(comboboxData);
            }

            if (result.Count > 0)
                result[0].selected = true;


            return result;
        }

        /// <summary>
        /// 取得某個角色的聲明, 獲取 userData.roles 列表中的所有角色聲明. separators = { ';', ',', ' ' }
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.roles is required. It is the list of roles whose claims to b retrived.</param>
        /// <returns>List of ComboboxData</returns>
        /// <remarks></remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<List<ComboboxData>> GetRoleClaims([FromBody] InputUserDt userData)
        {
            List<ComboboxData> result = new();


            try
            {
                char[] separators = { ';', ',', ' ' };
                //----------
                string[] roleArray = userData.roles.Split(separators);


                foreach (var role in roleArray)
                {
                    bool roleExist = await _roleManager.RoleExistsAsync(role);


                    if (roleExist == false)
                    {
                        //Code Enter Here
                    }
                    else
                    {
                        var roleId = await _roleManager.FindByNameAsync(role);
                        //----------
                        var listclaims = await _roleManager.GetClaimsAsync(roleId);


                        foreach (var claim in listclaims)
                        {
                            ComboboxData combo = new()
                            {
                                value = claim.Type + " : " + claim.Value,
                                text = claim.Type + " : " + claim.Value,
                                selected = false
                            };


                            result.Add(combo);
                        }
                    }
                }
            }
            catch
            {
                //Code Enter Here
            }

            if (result.Count > 0)
                result[0].selected = true;
            
            
            return result;
        }
        /// <summary>
        /// 取得某個使用者的聲明
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.UserName is required.</param>
        /// <returns>List of ComboboxData</returns>
        /// <remarks>if(userData.type != null 而且 userData.type != "") 僅返回給定類型的聲明.</remarks>
        [HttpPost]
        [AllowAnonymous]
        public async Task<List<ComboboxData>> GetUserClaims([FromBody] InputUserDt userData)
        {
            var claims = User?.Claims;
            //----------
            List<ComboboxData> result = new();


            //if ((userData.UserName != "") && (userData.UserName != User?.Identity?.Name))
            //{
                //Custom_IdentityUser? user = await _userManager.FindByNameAsync(userData.UserName);
                Custom_IdentityUser? user;
                //----------
                string? LoginUserName = User?.Identity.Name;


                if (userData.UserName == "")
                    user = await _userManager.FindByNameAsync(LoginUserName);
                else
                    user = await _userManager.FindByNameAsync(userData.UserName);

                if (user != null)
                {
                    claims = _userManager.GetClaimsAsync(user).Result;
                    
                    if ((userData.type != null) && (userData.type != ""))
                    {
                        var v = claims.Where(e => e.Value == userData.type).ToList();


                        claims = v;
                    }
                }
            //}

            foreach (Claim claim in claims)
            {
                ComboboxData combo = new()
                {
                    text = claim.Type,
                    value = claim.Value,
                    selected = false
                };


                result.Add(combo);
            }
            if (claims.Count() > 0)
                result[0].selected = true;


            return result;
        }
        //----------//----------//----------//----------//
        /// <summary>
        /// 增加某個角色的聲明
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.roles is required. It is a list , with separqtors ';', ',', ' ', of roles whose claims to be added. (userData.type, userData.value ) 形成要添加的新聲明 or userData.claims形成要添加的新聲明列表. Claims separator ';', type-value separator ':' ','</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息: 0 成功, 1新增聲明失敗, 2 新增聲明失敗, 沒有輸入聲明 3 建立聲明失敗, userData claims格式可能錯誤</remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> AddRoleClaim([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            result.errorCode = "0";//20250117_David
            result.message = "新增聲明成功...";//20250117_David

            try
            {
                char[] separators = { ';', ',', ' ' };
                //----------
                string[] roleArray = userData.roles.Split(separators);


                foreach (var role in roleArray)
                {
                    bool roleExist = await _roleManager.RoleExistsAsync(role);


                    if (roleExist == false)
                    {
                        //Code Enter Here
                    }
                    else
                    {
                        if (((userData.type == "") || (userData.value == "")) && (userData.claims == ""))
                        {
                            result.errorCode = "2";
                            //result.message = "新增聲明失敗，沒有輸入聲明";
                            //20250117_David(START)
                            if (userData.type == "")
                                result.message = "輸入錯誤([聲明類型]不得為空白，請 選取/輸入)";
                            else if (userData.value == "")
                                result.message = "輸入錯誤([聲明值]不得 輸入空字串/為空白，請(重新)輸入)";
                            //20250117_David(END)

                            //throw (new Exception()); //20250114_David
                        }
                        //----------//----------//----------//----------//----------//
                        var roleId = await _roleManager.FindByNameAsync(role);
                        
                        
						if ((userData.type != "") && (userData.value != ""))
                        {
                            Claim claim = new(userData.type.Trim(), userData.value.Trim());
                            //----------
                            IdentityResult claimResult = await _roleManager.AddClaimAsync(roleId, claim);


                            if (!claimResult.Succeeded)
                            {
                                result.errorCode = "1";
                                //result.message = "新增聲明失敗";
                                result.message = "新增聲明失敗："; //20250117_David
                                foreach (IdentityError? item in claimResult.Errors)
                                    result.message += @"<br/>" + item.Code;
                                result.message += "..."; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                        }
                        if (userData.claims != "")
                        {
                            string[] claims = userData.claims.Split(';');


                            foreach (string c in claims)
                            {
                                var one = c.Split(new char[] { ':', ',' });
                                //----------
                                Claim claimOne = new(one[0].Trim(), one[1].Trim());
                                //----------
                                IdentityResult claimResultOne = await _roleManager.AddClaimAsync(roleId, claimOne);


                                if (!claimResultOne.Succeeded)
                                {
                                    result.errorCode = "3";
                                    //result.message = "建立聲明失敗，userData claims 格式可能錯誤";
                                    result.message = "其他錯誤(userData claims 格式可能錯誤)"; //20250117_David

                                    //throw (new Exception()); //20250114_David
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    //result.message = "系統出錯";
                    result.message = "系統錯誤(" + ex.Message + ")"; //20250117_David

                    _logger.Error(ex);
                //}
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";
            
            
            return result;
        }
        /// <summary>
        /// 增加某個使用者的聲明
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.UserName is required. (userData.type, userData.value ) 形成要添加的新聲明 or userData.claims形成要添加的新聲明列表. Claims separator ';', type-value separator ':' ','</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息: 0 成功, 1 新增聲明失敗 2 新增聲明失敗, 沒有輸入聲明, 3 新增聲明失敗 user claims格式可能錯誤, 4 使用者不存在 </remarks>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> AddUserClaim([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            try
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(userData.UserName);


                if (user != null)
                {
                    if (((userData.type == "") || (userData.value == "")) && (userData.claims == ""))
                    {
                        result.errorCode = "2";
                        result.message = "新增聲明失敗，沒有輸入聲明";
                        //----------//----------//----------//----------//----------//
                        Exception ex = new();


                        throw (ex);
                    }
                    //----------//----------//----------//----------//----------//
                    if ((userData.type != "") && (userData.value != ""))
                    {
                        Claim claim = new(userData.type, userData.value);
                        //----------
                        IdentityResult claimResult = await _userManager.AddClaimAsync(user, claim);


                        if (!claimResult.Succeeded)
                        {
                            result.errorCode = "1";
                            result.message = "建立聲明失敗";

                            foreach (IdentityError? item in claimResult.Errors)
                                result.message += @"<br/>" + item.Code;
                            //----------//----------//----------//----------//----------//
                            Exception ex = new();


                            throw (ex);
                        }
                    }
                    if (userData.claims != "")
                    {
                        string[] claims = userData.claims.Split(';');


                        foreach (string c in claims)
                        {
                            var one = c.Split(new char[] { ':', ',' });
                            //----------
                            Claim claimOne = new(one[0], one[1]);
                            //----------
                            IdentityResult claimResultOne = await _userManager.AddClaimAsync(user, claimOne);


                            if (!claimResultOne.Succeeded)
                            {
                                result.errorCode = "3";
                                result.message = "建立聲明失敗，user claims 格式可能錯誤";
                                //----------//----------//----------//----------//----------//
                                Exception ex = new();


                                throw (ex);
                            }
                        }
                    }
                }
                else
                {
                    result.errorCode = "4";
                    result.message = "使用者不存在";
                    //----------//----------//----------//----------//----------//
                    Exception ex = new();


                    throw (ex);
                }
            }
            catch (Exception ex)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";

                    _logger.Error(ex);
                }
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            if (result.errorCode == "0")
                _trace.Index2 = "Modify Authorization";
            
            
            return result;
        }
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> AddUserClaim2([FromBody] InputUserDt userData) //20250117_David
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            result.errorCode = "0";
            result.message = "新增聲明成功...";

            try
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(userData.UserName);


                if (user != null)
                {
                    bool flag1_1 = false; //20250117_David
                    bool flag1_2 = false; //20250117_David
                    bool flag2 = false; //20250117_David


                    if (string.IsNullOrEmpty(userData.type)) //20250117_David
                        flag1_1 = true;
                    if (string.IsNullOrEmpty(userData.value)) //20250117_David
                        flag1_2 = true;
                    if (string.IsNullOrEmpty(userData.claims)) //20250117_David
                        flag2 = true;

                    //if (((userData.type == "") || (userData.value == "")) && (userData.claims == ""))
                    if ((flag1_1 || flag1_2) && flag2) //20250117_David
                    {
                        result.errorCode = "2";
                        //if (userData.type == "")
                        if (flag1_1) //20250117_David
                            result.message = "輸入錯誤([聲明類型]不得為空白，請 選取/輸入)";
                        //else if  (userData.value == "")
                        else if  (flag1_2) //20250117_David
                            result.message = "輸入錯誤([聲明值]不得 輸入空字串/為空白，請(重新)輸入)";

                        //throw (new Exception()); //20250114_David
                    }
                    else
                    {
                        //if ((userData.type != "") && (userData.value != ""))
                        if (!flag1_1 && !flag1_2) //20250117_David
                        {
                            Claim claim = new(userData.type, userData.value);
                            //----------
                            IdentityResult claimResult = await _userManager.AddClaimAsync(user, claim);


                            if (!claimResult.Succeeded)
                            {
                                result.errorCode = "1";
                                result.message = "新增聲明失敗：";
                                foreach (IdentityError? item in claimResult.Errors)
                                    result.message += @"<br/>" + item.Code;
                                result.message += "...";

                                //throw (new Exception()); //20250114_David
                            }
                        }
                        //else if (userData.claims != "")
                        else if (!flag2) //20250117_David
                        {
                            //string[] claims = userData.claims.Split(';');
                            string[] claims = userData.claims.Split(','); //20250117_David


                            foreach (string c in claims)
                            {
                                //var one = c.Split(new char[] { ':', ',' });
                                var one = c.Split(new char[] { '=' }); //20250117_David
                                //----------
                                Claim claimOne = new(one[0], one[1]);
                                //----------
                                IdentityResult claimResultOne = await _userManager.AddClaimAsync(user, claimOne);


                                if (!claimResultOne.Succeeded)
                                {
                                    result.errorCode = "3";
                                    result.message = "其他錯誤(userData claims 格式可能錯誤)";

                                    //throw (new Exception()); //20250114_David
                                }
                            }
                        }
                    }
                }
                else
                {
                    result.errorCode = "4";
                    result.message = "資料錯誤(該使用者資料不存在)";

                    //throw (new Exception()); //20250114_David
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    result.message = "系統錯誤(" + ex.Message + ")";

                    _logger.Error(ex);
                //}
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            if (result.errorCode == "0")
                _trace.Index2 = "Modify Authorization";
            
            
            return result;
        }
        //----------//----------//----------//----------//
        /// <summary>
        /// 刪除某個角色的聲明
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.roles is required. It is a list , with separqtors ';', ',', ' ', of roles whose claims to be added. (userData.type, userData.value ) 形成要添加的新聲明 or userData.claims形成要添加的新聲明列表. Claims separator ';', type-value separator ':' ','</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息: 0 移除聲明成功, 1 移除聲明失敗,  3 移除失敗, userData claims格式可能錯誤</remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> RemoveRoleClaim([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            try
            {
                char[] separators = { ';', ',', ' ' };
                //----------
                string[] roleArray = userData.roles.Split(separators);


                //if (roleArray.IsNullOrEmpty())
                if ((roleArray == null) || (roleArray.Count() <= 0)) //20241223_博士
                {
                    result.errorCode = "2";
                    //result.message = "角色不存在，userData claims可能格式錯誤";
                    result.message = "輸入錯誤(欲刪除角色最少要 1 個)"; //20250117_David

                    //throw (new Exception()); //20250114_David
                }
                //----------//----------//----------//----------//----------//
                foreach (var role in roleArray)
                {
                    bool roleExist = await _roleManager.RoleExistsAsync(role);


                    if (roleExist == false)
                    {
                        //Code Enter Here
                    }
                    else
                    {
                        var roleId = await _roleManager.FindByNameAsync(role);

                            
                        if ((userData.type != "") && (userData.value != ""))
                        {
                            Claim claim = new(userData.type.Trim(), userData.value.Trim());
                            //----------
                            var claimResult = await _roleManager.RemoveClaimAsync(roleId, claim);


                            if (claimResult.Succeeded)
                            {
                                result.errorCode = "0";
                                //result.message = "移除聲明成功";
                                result.message = "移除聲明成功..."; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                            else
                            {
                                result.errorCode = "1";
                                //result.message = "移除聲明失敗";
                                result.message = "移除聲明失敗："; //20250117_David
                                foreach (IdentityError? item in claimResult.Errors)
                                    result.message += @"<br/>" + item.Code;
                                result.message += "..."; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                        }
                        if (userData.claims != "")
                        {
                            string[] claims = userData.claims.Split(';');


                            foreach (string c in claims)
                            {
                                var one = c.Split(new char[] { ':', ',' });
                                //----------
                                Claim claimOne = new(one[0].Trim(), one[1].Trim());
                                //----------
                                IdentityResult claimResultOne = await _roleManager.RemoveClaimAsync(roleId, claimOne);


                                if (!claimResultOne.Succeeded)
                                {
                                    result.errorCode = "3";
                                    //result.message = "移除聲明失敗，userData claims格式可能錯誤";
                                    result.message = "其他錯誤(userData claims 格式可能錯誤)"; //20250117_David

                                    //throw (new Exception()); //20250114_David
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    //result.message = "系統出錯";
                    result.message = "系統錯誤(" + ex.Message + ")"; //20250117_David

                    _logger.Error(ex);
                //}
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";


            return result;
        }
        /// <summary>
        /// 刪除某個使用者的聲明
        /// </summary>
        /// <param name="userData">InputUserDt, only userData.UserName is required. (userData.type userData.value) is the claims to be removed. userData.claims is the list of claims to be removed.  Claims separator ';', type-value separator ':' ','</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息: 0 移除聲明成功, 1 移除聲明失敗, 2 角色不存在, userData.roles可能格式錯誤, 3 移除失敗, userData claims格式可能錯誤</remarks>
        [HttpPost]
        [AllowAnonymous]
        [Trace]
        public async Task<Result_Model> RemoveUserClaim([FromBody] InputUserDt userData)
        {
            string? currentUerName = User?.Identity.Name;


            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);


                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            try
            {
                Custom_IdentityUser? user = await _userManager.FindByNameAsync(userData.UserName);


                if (user != null)
                {
                    if ((userData.type == null) || (userData.type == ""))
                    {
                        //result.errorCode = "3";
                        ////result.message = "TypeValue資料不得為空";
                        //result.message = "輸入錯誤([聲明值]不得 輸入空字串/為空白，請(重新)輸入)"; //20250117_David

                        ////return result;
                    }
                    else
                    {
                        //string type = userData.type.Split(":")[0].Trim();
                        string type = userData.type.Trim();
                        //string value = userData.type.Split(":")[1].Trim();
                        string value = userData.value.Trim();
                        //----------
                        Claim claim = new(type, value);
                        //----------
                        IdentityResult claimResult = await _userManager.RemoveClaimAsync(user, claim);


                        if (claimResult.Succeeded)
                        {
                            result.errorCode = "0";
                            //result.message = "移除聲明成功";
                            result.message = "移除聲明成功..."; //20250117_David

                            //throw (new Exception()); //20250114_David
                        }
                        else
                        {
                            result.errorCode = "1";
                            //result.message = "移除聲明失敗";
                            result.message = "刪除聲明失敗："; //20250117_David
                            foreach (IdentityError? item in claimResult.Errors)
                                result.message += @"<br/>" + item.Code;
                            result.message += "..."; //20250117_David

                            //throw (new Exception()); //20250114_David
                        }
                    }
                    if (userData.claims != "")
                    {
                        string[] claims = userData.claims.Split(';');


                        foreach (string c in claims)
                        {
                            var one = c.Split(new char[] { ':', ',' });
                            //----------
                            Claim claimOne = new(one[0].Trim(), one[1].Trim());
                            //----------
                            IdentityResult claimResultOne = await _userManager.RemoveClaimAsync(user, claimOne);


                            if (!claimResultOne.Succeeded)
                            {
                                result.errorCode = "3";
                                //result.message = "移除聲明失敗, userData claims 格式可能錯誤";
                                result.message = "其他錯誤(userData claims 格式可能錯誤)"; //20250117_David

                                //throw (new Exception()); //20250114_David
                            }
                        }
                    }
                }
                else
                {
                    result.errorCode = "1";
                    //result.message = "使用者不存在";
                    result.message = "資料錯誤(該使用者資料不存在)"; //20250117_David

                    //throw (new Exception()); //20250114_David
                }

            }
            catch (Exception ex)
            {
                //if (result.errorCode == "0")
                //{
                    result.errorCode = "9";
                    //result.message = "系統出錯";
                    result.message = "系統錯誤(" + ex.Message + ")"; //20250117_David

                    _logger.Error(ex);
                //}
            }

            SaveTrace(int.Parse(result.errorCode), result.message);

            //if (result.errorCode == "0")
                //_trace.Index2 = "Modify Authorization";


            return result;
        }
        #endregion ClaimManager

        #region helpers
        [AllowAnonymous]
        private async Task<bool> SectionPermit(string section = "AddRoles", string roleToAdd = "")
        {
            bool ret = false;
            //----------
            var vv = _config.GetSection(section);
            //-----
            var pairs = vv.AsEnumerable();
            //----
            var find = pairs.Where(e => e.Key == roleToAdd);
            
            
            //if (find.IsNullOrEmpty())
            if ((find == null) || (find.Count() <= 0)) //20241223_博士
            	return true;
            else
            {
                foreach (var item in find)
                {
                    var type = item.Key;
                    string value = item.Value ?? "";
                    if (roleToAdd == type)
                    {
                        var roles = value.Split(",");
                        List<string> roleNames = new List<string>(roles);

                        var re = await IsInAnyRole(null, roleNames);
                        if (re.errorCode == "0") return true;

                    }
                }
            }
            
            
            return ret;
        }

        #endregion helpers

        #region Account lockout

        /// <summary>
        /// 鎖定帳戶, 不能再被登入
        /// </summary>
        /// <param name="userQueryData">查詢條件, 空("")成員表示忽略</param>
        /// <param name="EndDatetime"> 鎖定帳戶結束日期時間, 字符串, 空("")表示忽略, 示例 "20230312123000 +08:00"</param>
        /// <param name="format">結束日期時間格式, 示例 "yyyyMMddHHmmss zzz", 默認"yyyyMMddHHmmss zzz"</param>
        /// <returns>Result_Model</returns>
        /// <remarks>
        /// userQueryData.UserName : startsWith
        /// userQueryData.bUserNameExact and userQueryData.UserName : EndsWith
        /// userQueryData.uname : StartsWith
        /// userQueryData.bBranchExact and userQueryData.branch : EndsWith
        /// userQueryData.branch : StartsWith
        /// userQueryData.ubuild :StartsWith;
        /// userQueryData.udateBegin : Greater or equal userQueryData.udateBegin)
        /// userQueryData.udateEnd : Less or Equal userQueryData.udateEnd
        /// 回傳訊息: 0 鎖定帳戶成功, 1 鎖定帳戶失敗, 2 鎖定帳戶失敗, 可能時間格式失敗, 9 系統出錯
        /// </remarks>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> EnableLockoutAccounts([FromBody] UserQueryData userQueryData, string? EndDatetime, string? format = null)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            CultureInfo provider = CultureInfo.InvariantCulture;

            if (format == null || format == "")
                format = "yyyyMMddHHmmss zzz";  // 20230312123000 +08:00

            Result_Model result = new();
            result.errorCode = "0";
            result.message = "鎖定帳戶成功";

            try
            {

                var listUsers = QueryUsersForUpdate(userQueryData);
                foreach (var userOne in listUsers)
                {
                    var r = await _userManager.SetLockoutEnabledAsync(userOne, true);
                    if (r.Succeeded)
                    {
                        if (EndDatetime != null)
                        {
                            var offset = DateTimeOffset.ParseExact(EndDatetime, format, provider);
                            var r1 = await _userManager.SetLockoutEndDateAsync(userOne, offset);
                            if (!r1.Succeeded)
                            {
                                result.errorCode = "2";
                                result.message = "鎖定帳戶失敗.EndDateTime" + " " + userOne.UserName;
                                Exception ex = new();
                                throw (ex);
                            }
                        }
                    }
                    else
                    {
                        result.errorCode = "1";
                        result.message = "鎖定帳戶失敗" + " " + userOne.UserName;
                        Exception ex = new();
                        throw (ex);
                    }
                }
            }
            catch (Exception ex)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                    _logger.Error(ex);
                }
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            //if (result.errorCode == "0") _trace.Index2 = "Modify Authorization";
            return result;

        }
        /// <summary>
        /// 停止鎖定帳戶
        /// </summary>
        /// <param name="userQueryData">查詢條件, 空("")成員表示忽略</param>
        /// <returns>Result_Model</returns>
        /// <remarks>
        /// userQueryData.UserName : startsWith
        /// userQueryData.bUserNameExact and userQueryData.UserName : EndsWith
        /// userQueryData.uname : StartsWith
        /// userQueryData.bBranchExact and userQueryData.branch : EndsWith
        /// userQueryData.branch : StartsWith
        /// userQueryData.ubuild :StartsWith;
        /// userQueryData.udateBegin : Greater or equal userQueryData.udateBegin)
        /// userQueryData.udateEnd : Less or Equal userQueryData.udateEnd
        /// 回傳訊息: 0 停止鎖定帳戶成功, 1 停止鎖定帳戶失敗 2 停止鎖定帳戶失敗找不到帳戶, 9 系統出錯
        /// </remarks>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> DisableLockoutAccounts([FromBody] UserQueryData userQueryData)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            Result_Model result = new();
            result.errorCode = "0";
            result.message = "停止鎖定帳戶成功";
            try
            {
                var listUsers = QueryUsersForUpdate(userQueryData);
                
                
                //if (listUsers.IsNullOrEmpty())
                if ((listUsers == null) || (listUsers.Count() <= 0)) //20241223_博士
                {
                    result.errorCode = "2";
                    result.message = "停止鎖定帳戶失敗, 找不到帳戶";
                    //----------//----------//----------//----------//----------//
                    Exception ex = new();
                    
                    
                    throw (ex);
                }
                //----------//----------//----------//----------//----------//
                foreach (var userOne in listUsers)
                {
                    var r = await _userManager.SetLockoutEnabledAsync(userOne, false);
                    if (r.Succeeded)
                    {

                    }
                    else
                    {
                        result.errorCode = "1";
                        result.message = "停止鎖定帳戶失敗" + " " + userOne.UserName;
                        Exception ex = new();
                        throw (ex);
                    }
                }
            }
            catch (Exception ex)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                    _logger.Error(ex);
                }
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            //if (result.errorCode == "0") _trace.Index2 = "Modify Authorization";
            return result;

        }
        #endregion Account lockout


        #region DoctorCode
        ///// <summary>
        ///// 註冊使用者
        ///// </summary>
        ///// <param name="model"></param>
        ///// <returns></returns>
        //[HttpPost("register")]
        //[Trace]
        ////[Authorize(Policy = "uuManager")]
        //private async Task<IActionResult> Register([FromBody] InputRegisterDt model)
        //{
        //    ////////////extra stuff////////////////////////
        //    ClaimsPrincipal cp = HttpContext.User;  // the current login user, for reference only
        //    var current_User = _userManager.GetUserAsync(HttpContext.User).Result;  // the current login user, for reference only
        //    if (ModelState.IsValid)
        //    {
        //        var existingUser = await this._userManager.FindByNameAsync(model.Uid);
        //        if (existingUser == null)
        //        {
        //            Custom_IdentityUser user = new()
        //            {
        //                UserName = model.Uid,
        //                Uid = model.Uid,
        //                Uname = model.Name,
        //                Companycode = model.Companycode
        //            };
        //            IdentityResult result = this._userManager.CreateAsync(user, model.Password).Result;
        //            if (result.Succeeded)
        //            {
        //                await _userManager.AddToRoleAsync(user, "user");
        //                Add("Registered", user.UserName);
        //                Add("RegisteredName", user.Uname);
        //                if (user.Companycode != null) Add("RegisteredCompanycode", user.Companycode);
        //                //SaveTrace(200, "Success");
        //                return Created("", model);
        //            }
        //        }
        //    }
        //    //SaveTrace(400);
        //    return BadRequest();
        //}
        // check th claim of the login user
        /// <summary>
        /// 檢查當下登入者有無某個聲明, 不包括角色聲明
        /// </summary>
        /// <param name="type">聲明類別</param>
        /// <param name="value">聲明值</param>
        /// <returns>Result_Model </returns>
        /// <remark> 回傳訊息: 0 成功, 1 失敗</remark>
        [HttpGet]
        public Result_Model HasClaim(string type, string value)
        {
            Result_Model result = new();
            ClaimsPrincipal cp = HttpContext.User;  // the current login user
            bool b = cp.HasClaim(type, value);
            if (b)
            {
                //SaveTrace(200, "Has Claim");
                //return Ok("Has Claim");
                result.errorCode = "0";
                result.message = "成功";
            }
            else
            {
                result.errorCode = "1";
                result.message = "失敗";
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 建議聲明類別
        /// </summary>
        /// <remarks>建議聲明類別</remarks>
        /// <returns></returns>
        [HttpGet]
        //[Authorize(Roles = "user")]
        //[Trace(OKNote = "Good", FailNote = "Bad")]
        public List<string> AllClaimTypes()
        {
            var ss = TempData.Peek("MyTest") ?? "";
            List<string> list = new();
            list.Add("http://www.newimage.com.tw/doc/claims/readkey");
            list.Add("http://www.newimage.com.tw/doc/claims/writekey");
            list.Add("http://www.newimage.com.tw/doc/claims/readlock");
            list.Add("http://www.newimage.com.tw/doc/claims/writelock");
            list.Add(ClaimTypes.Name);
            list.Add(ClaimTypes.Actor);
            list.Add(ClaimTypes.Anonymous);
            list.Add(ClaimTypes.Authentication);
            list.Add(ClaimTypes.AuthenticationInstant);
            list.Add(ClaimTypes.AuthenticationMethod);
            list.Add(ClaimTypes.AuthorizationDecision);
            list.Add(ClaimTypes.CookiePath);
            list.Add(ClaimTypes.Country);
            list.Add(ClaimTypes.Country);
            list.Add(ClaimTypes.DateOfBirth);
            list.Add(ClaimTypes.DenyOnlyPrimaryGroupSid);
            list.Add(ClaimTypes.DenyOnlyPrimarySid);
            list.Add(ClaimTypes.DenyOnlySid);
            list.Add(ClaimTypes.DenyOnlyWindowsDeviceGroup);
            list.Add(ClaimTypes.Dns);
            list.Add(ClaimTypes.Dsa);
            list.Add(ClaimTypes.Email);
            list.Add(ClaimTypes.Expiration);
            list.Add(ClaimTypes.Expired);
            list.Add(ClaimTypes.Gender);
            list.Add(ClaimTypes.GivenName);
            list.Add(ClaimTypes.GroupSid);
            list.Add(ClaimTypes.Hash);
            list.Add(ClaimTypes.HomePhone);
            list.Add(ClaimTypes.IsPersistent);
            list.Add(ClaimTypes.Locality);
            list.Add(ClaimTypes.MobilePhone);
            list.Add(ClaimTypes.Name);
            list.Add(ClaimTypes.NameIdentifier);
            list.Add(ClaimTypes.OtherPhone);
            list.Add(ClaimTypes.PostalCode);
            list.Add(ClaimTypes.PrimaryGroupSid);
            list.Add(ClaimTypes.PrimarySid);
            list.Add(ClaimTypes.Role);
            list.Add(ClaimTypes.Rsa);
            list.Add(ClaimTypes.SerialNumber);
            list.Add(ClaimTypes.Sid);
            list.Add(ClaimTypes.StateOrProvince);
            list.Add(ClaimTypes.StreetAddress);
            list.Add(ClaimTypes.Surname);
            list.Add(ClaimTypes.System);
            list.Add(ClaimTypes.Thumbprint);
            list.Add(ClaimTypes.Upn);
            list.Add(ClaimTypes.Uri);
            list.Add(ClaimTypes.UserData);
            list.Add(ClaimTypes.Version);
            list.Add(ClaimTypes.Webpage);
            list.Add(ClaimTypes.WindowsAccountName);
            list.Add(ClaimTypes.WindowsDeviceClaim);
            list.Add(ClaimTypes.WindowsDeviceGroup);
            list.Add(ClaimTypes.WindowsFqbnVersion);
            list.Add(ClaimTypes.WindowsSubAuthority);
            list.Add(ClaimTypes.WindowsUserClaim);
            list.Add(ClaimTypes.X500DistinguishedName);

            //TempData["MyTest"] = "!2345";
            //Add("A", "B");
            //SaveTrace(200, "AllClaimTypes");
            return list;
        }

        /// <summary>
        /// 檢查用戶是否有任何要核對的角色(role)。
        /// </summary>
        /// <param name="userName">用戶名稱ID, 如果是空白就是登入者</param>
        /// <param name="roleNames">要核對的角色列</param>
        /// <returns></returns>
        /// <remark> 回傳訊息: 0 成功, 1 失敗, 9 系統出錯</remark>
        [HttpPost]
        [Trace]
        //[Authorize(Roles = "user")]
        public async Task<Result_Model> IsInAnyRole(string? userName, [FromBody] List<string> roleNames)
        {
            //var v0 = Request.HttpContext.Connection.LocalIpAddress;
            //var v = HttpContext.Request;
            //var remoteIpAddress = v.HttpContext.Connection.RemoteIpAddress;
            //try
            //{
            //    var v30 = TempData.Peek("ClientIP") ?? "";
            //}
            //catch//(Exception ex)
            //{
            //}
            //TempData["ClientIP"] = remoteIpAddress;
            //var v3 = TempData.Peek("ClientIP") ?? "";
            //ClaimsPrincipal cp = HttpContext.User;  // the current login user

            string currentUserName = User.Identity?.Name ?? "";
            if (userName == null || userName == "") userName = currentUserName;

            Result_Model result = new Result_Model();
            result.errorCode = "1";
            result.message = "失敗";
            try
            {
                foreach (string aGroup in roleNames)
                {
                    bool user1 = User.IsInRole(aGroup);
                    IList<Custom_IdentityUser> userList = await _userManager.GetUsersInRoleAsync(aGroup);
                    var user = userList.First(e => e.UserName == userName);
                    if (user != null)
                    {
                        result.errorCode = "0";
                        result.message = "成功";
                    }
                }
            }
            catch //(Exception ex)
            {
                result.errorCode = "9";
                result.message = "系統出錯";
            }

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 檢查用戶是否有全部要核對的角色(role)。
        /// </summary>
        /// <param name="userName">用戶名稱ID, 如果是空白就是登入者</param>
        /// <param name="roleNames">要核對的角色列</param>
        /// <returns></returns>
        [HttpPost]

        //[Authorize(Roles = "user")]
        public async Task<Result_Model> IsInAllRole(string? userName, [FromBody] List<string> roleNames)
        {
            // ClaimsPrincipal cp = HttpContext.User;  // the current login user

            string currentUserName = User.Identity?.Name ?? "";
            if (userName == null || userName == "") userName = currentUserName;

            Result_Model result = new Result_Model();
            result.errorCode = "0";
            result.message = "成功";

            foreach (string aGroup in roleNames)
            {
                var userList = await _userManager.GetUsersInRoleAsync(aGroup);
                var user = userList.First(e => e.UserName == userName);
                if (user == null)
                {
                    //SaveTrace(400, "Do not have any Role");
                    //BadRequest("Do not have any role");
                    result.errorCode = "1";
                    result.message = "失敗";
                    return result;
                }
            }
            //SaveTrace(200, "In All Role");
            //return Ok("In All Role");
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 檢查目前登入者是否有任何要核對的聲明的聲明(claim)。 
        /// </summary>
        /// <param name="claims">要核對的聲明列</param>
        /// <returns>Result_Model</returns>
        /// <remarks>包括登入者聲明, 登入者角色聲明, 是否有任何要核對的聲明的聲明</remarks>
        [HttpPost]

        //[Authorize(Roles = "user")]
        public async Task<Result_Model> HasClaimAny([FromBody] List<OneClaim> claims)
        {
            Result_Model result = new Result_Model();
            result.errorCode = "0";
            result.message = "成功";

            ClaimsPrincipal cp = HttpContext.User;  // the current login user
            foreach (OneClaim aClaim in claims)
            {
                bool bb = cp.HasClaim(aClaim.Type, aClaim.Value);
                if (bb)
                {
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }
            }

            string currentUserName = User.Identity?.Name ?? "";
            Custom_IdentityUser? user = await _userManager.FindByNameAsync(currentUserName);
            IList<string> roles = await _userManager.GetRolesAsync(user);
            foreach (var role in roles)
            {
                var roleId = await _roleManager.FindByNameAsync(role);
                var listclaims = await _roleManager.GetClaimsAsync(roleId);
                foreach (var claim in listclaims)
                {
                    //result.claims += claim.Type + ":" + claim.Value + ", ";
                    foreach (OneClaim aClaim in claims)
                    {
                        if (aClaim.Type == claim.Type && aClaim.Value == claim.Value)
                        {
                            SaveTrace(int.Parse(result.errorCode), result.message);
                            return result;
                        }
                    }
                }
            }
            result.errorCode = "1";
            result.message = "失敗";

            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;

        }

        /// <summary>
        /// 檢查目前登入者是否有全部要核對的聲明(claim)。 
        /// </summary>
        /// <param name="claims">要核對的聲明列</param>
        /// <returns>Result_Model</returns>
        /// <remarks>包括登入者聲明, 登入者角色聲明, 是否有全部要核對的聲明的聲明</remarks>
        [HttpPost]
        [Trace]
        // [Authorize(Roles = "user")]
        public async Task<Result_Model> HasClaimAll([FromBody] List<OneClaim> claims)
        {
            Result_Model result = new Result_Model();
            result.errorCode = "0";
            result.message = "成功";

            ClaimsPrincipal cp = HttpContext.User;  // the current login user
                                                    //bool bResult = true;
            foreach (OneClaim aClaim in claims)
            {
                bool bb = cp.HasClaim(aClaim.Type, aClaim.Value);
                if (!bb)
                {
                    string currentUserName = User.Identity?.Name ?? "";
                    Custom_IdentityUser? user = await _userManager.FindByNameAsync(currentUserName);
                    IList<string> roles = await _userManager.GetRolesAsync(user);
                    foreach (var role in roles)
                    {
                        var roleId = await _roleManager.FindByNameAsync(role);
                        var listclaims = await _roleManager.GetClaimsAsync(roleId);
                        foreach (var claim in listclaims)
                        {
                            if (aClaim.Type == claim.Type && aClaim.Value == claim.Value)
                            {
                                bb = true;
                                break;
                            }
                        }
                    }
                }
                if (!bb)
                {
                    result.errorCode = "1";
                    result.message = "失敗";
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 檢查用戶是否有給定的聲明
        /// </summary>
        /// <param name="username">用戶名稱ID</param>
        /// <param name="type">聲明的類型</param>
        /// <param name="value">聲明的定值</param>
        /// <returns>Result_Model</returns>
        /// <remarks>包括登入者聲明, 登入者角色聲明, 是否有給定的聲明</remarks>
        //[HttpGet("UserHasClaim")]
        [HttpGet]

        //[Authorize(Roles = "uu")]  // You can have more than one
        //[Authorize(Roles = "user")]
        public async Task<Result_Model> UserHasClaim(string? username, string type, string value)
        {
            Result_Model result = new Result_Model();
            result.errorCode = "0";
            result.message = "成功";

            Custom_IdentityUser? user;
            var claims = User?.Claims;

            string? currentUerName = User?.Identity.Name;

            if (username != "" && username != User?.Identity.Name)
            {
                user = await _userManager.FindByNameAsync(username);
                claims = _userManager.GetClaimsAsync(user).Result;
            }
            else user = await _userManager.FindByNameAsync(currentUerName);

            //var v = HttpContext.Request;
            //var v1 = HttpContext.Request.HttpContext.Request;
            //var otheruser = await _userManager.FindByNameAsync(username);
            try
            {
                //IList<Claim> claimList = await _userManager.GetClaimsAsync(otheruser);
                //foreach (Claim aClaim in claimList)
                foreach (Claim aClaim in claims)
                {
                    if (aClaim.Type == type && aClaim.Value == value)
                    {
                        //SaveTrace(200, "Has Claim");
                        //return Ok("Has Claim");
                        SaveTrace(int.Parse(result.errorCode), result.message);
                        return result;
                    }
                }

                IList<string> roles = await _userManager.GetRolesAsync(user);
                foreach (var role in roles)
                {
                    var roleId = await _roleManager.FindByNameAsync(role);
                    var listclaims = await _roleManager.GetClaimsAsync(roleId);
                    foreach (var claim in listclaims)
                    {
                        {
                            if (claim.Type == type && claim.Value == value)
                            {
                                return result;
                            }
                        }
                    }
                }
            }
            catch//(Exception ex)
            {

            }
            result.errorCode = "1";
            result.message = "失敗";
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// get all claim value of a claim type. Separated by ':"
        /// </summary>
        /// <param name="username"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<string> GetUserClaim(string? username, string type)
        {
            string result = "";

            ClaimsPrincipal cp = HttpContext.User;  // the current login user

            Custom_IdentityUser? user;
            var claims = /*User?*/cp.Claims;

            string? currentUerName = /*User?*/cp.Identity.Name;

            if (username != "" && username != cp.Identity.Name)
            {
                user = await _userManager.FindByNameAsync(username);
                claims = _userManager.GetClaimsAsync(user).Result;
            }
            else user = await _userManager.FindByNameAsync(currentUerName);


            try
            {
                foreach (Claim aClaim in claims)
                {
                    if (aClaim.Type == type)
                    {
                        result += aClaim.Value + ";";
                    }
                }

                IList<string> roles = await _userManager.GetRolesAsync(user);
                foreach (var role in roles)
                {
                    var roleId = await _roleManager.FindByNameAsync(role);
                    var listclaims = await _roleManager.GetClaimsAsync(roleId);
                    foreach (var claim in listclaims)
                    {
                        {
                            if (claim.Type == type)
                            {
                                result += claim.Value + ";";
                            }
                        }
                    }
                }
            }
            catch//(Exception ex)
            {

            }
            return result;
        }

        /// <summary>
        /// 檢查用戶是否有要核對的聲明
        /// </summary>
        /// <param name="username">用戶名稱ID</param>
        /// <param name="claims">要核對的聲明列</param>
        /// <returns>Result_Model</returns>
        /// <remarks>包括登入者聲明, 登入者角色聲明, 是否有要核對的聲明</remarks>
        [HttpPost]

        //[Authorize(Roles = "uu")]  // You can have more than one
        //[Authorize(Roles = "user")]
        public async Task<Result_Model> UserHasClaimAny(string? username, [FromBody] List<OneClaim> claims)
        {
            Result_Model result = new Result_Model();
            result.errorCode = "0";
            result.message = "成功";
            foreach (var claim in claims)
            {
                var r = await UserHasClaim(username, claim.Type, claim.Value);
                if (r.errorCode == "0")
                {
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }
            }
            result.errorCode = "1";
            result.message = "失敗";
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 檢查目前登入者是否有全部要核對的聲明(claim)。 
        /// </summary>
        /// <param name="username">用戶名稱ID</param>
        /// <param name="claims">要核對的聲明列</param>
        /// <returns>Result_Model</returns>
        /// <remarks>包括登入者聲明, 登入者角色聲明, 是否有要核對的聲明</remarks>
        [HttpPost]

        //[Authorize(Roles = "uu")]  // You can have more than one
        //[Authorize(Roles = "user")]
        public async Task<Result_Model> UserHasClaimAll(string? username, [FromBody] List<OneClaim> claims)
        {
            Result_Model result = new Result_Model();
            result.errorCode = "1";
            result.message = "失敗";

            foreach (var claim in claims)
            {
                var r = await UserHasClaim(username, claim.Type, claim.Value);
                if (r.errorCode != "0")
                {
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }
            }
            result.errorCode = "0";
            result.message = "成功";
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        ///// <summary>
        ///// 註冊uu使用者
        ///// </summary>
        ///// <remarks>新開戶</remarks>
        ///// <returns></returns>
        //[HttpPost("registerUU")]
        ////[Authorize(Policy = "superManager")]
        //[Authorize(Roles = "super")]
        //private async Task<IActionResult> RegisterUU([FromBody] InputRegisterDt model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        var existingUser = await this._userManager.FindByNameAsync(model.Uid);
        //        if (existingUser == null)
        //        {
        //            Custom_IdentityUser user = new()
        //            {
        //                UserName = model.Uid,
        //                Uid = model.Uid,
        //                Uname = model.Name,
        //                Companycode = model.Companycode
        //            };
        //            IdentityResult result = _userManager.CreateAsync(user, model.Password).Result;
        //            if (result.Succeeded)
        //            {
        //                Add("Registered", user.UserName);
        //                Add("RegisteredName", user.Uname);
        //                if (user.Companycode != null) Add("RegisteredCompanycode", user.Companycode);

        //                //SaveTrace(200, "Success");
        //                await _userManager.AddToRoleAsync(user, "uu");
        //                return Created("", model);
        //            }
        //        }
        //    }
        //    //SaveTrace(400);
        //    return BadRequest();
        //}
        ///// <summary>
        ///// 登入使用者
        ///// </summary>
        ///// <remarks>登入</remarks>
        ///// <returns></returns>
        //[HttpPost("login")]
        //[Trace]
        ////[ValidateAntiForgeryToken]
        //private async Task<IActionResult> Login([FromBody] InputLoginDt model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        Custom_IdentityUser? user = await _userManager.FindByNameAsync(model.Uid);
        //        if (user != null)
        //        {
        //            var passwordCheck = await _signInManager.CheckPasswordSignInAsync(user, model.Password, false);
        //            if (passwordCheck.Succeeded)
        //            {
        //                List<Claim> claims = new()
        //                {
        //                    new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
        //                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        //                    new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName)
        //                };
        //                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Tokens:Key"]));
        //                var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        //                JwtSecurityToken token = new(
        //                    _config["Tokens:Issuer"],
        //                    _config["Tokens:Audience"],
        //                    claims,
        //                    expires: DateTime.UtcNow.AddHours(3),
        //                    signingCredentials: credentials);
        //                TempData["CurrentUserID"] = model.Uid;
        //                TempData["CurrentUserName"] = user.Uname;
        //                //SaveTrace(200, "Login OK");
        //                return Ok(new
        //                {
        //                    token = new JwtSecurityTokenHandler().WriteToken(token),
        //                    expiration = token.ValidTo
        //                });
        //            }
        //        }
        //        else
        //        {
        //            SaveTrace(401, "Login Failed: Invalid Uid or password");
        //            return Unauthorized("Login Failed: Invalid Uid or password");
        //        }
        //    }
        //    //SaveTrace(400, "Login failure");
        //    return BadRequest("Login failure");
        //}
        ///// <summary>
        ///// 登出使用者
        ///// </summary>
        ///// <returns></returns>
        //[Trace]
        //[HttpPost("logout")]
        //private async Task<IActionResult> Logout()
        //{
        //    await _signInManager.SignOutAsync();
        //    //SaveTrace(200, "Logout successful");
        //    return Ok("Logout successful");
        //    //return RedirectToAction("Index", "Home");
        //}
        public class OneClaim
        {
            [Required]
            public string Type { get; set; } = "";
            [Required]
            public string Value { get; set; } = "";
        }
        #endregion
    }    //EndLine

}
