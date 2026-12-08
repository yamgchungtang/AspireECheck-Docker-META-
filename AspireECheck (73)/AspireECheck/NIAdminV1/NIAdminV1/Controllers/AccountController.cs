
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
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NIAdminV1.Models;
using NIAdminV1.OutputModels;
using NIECheckCommon.Common;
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
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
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
    [Authorize]
    //[Authorize(Roles = "uu")]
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

        /// <summary>
        /// UpdateUser's reflection-based "copy every same-named property" update never touches these -
        /// they are either Identity-internal/security-critical (PasswordHash, SecurityStamp,
        /// ConcurrencyStamp, the Normalized* columns FindByNameAsync/FindByEmailAsync rely on, the
        /// lockout/2FA bookkeeping fields, this app's own RefreshToken pair) or the row's own identity
        /// (Id/UserName - renaming requires UserManager.SetUserNameAsync so Normalized* stays in sync,
        /// not a blind property copy). Without this guard, any caller that posts a partial
        /// Custom_IdentityUser (i.e. doesn't also happen to set these - the common case) silently wipes
        /// them to null/default, which can lock the account out of password login and break
        /// FindByNameAsync for it from then on.
        /// </summary>
        private static readonly HashSet<string> _updateUserProtectedFields = new()
        {
            "Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed",
            "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed",
            "TwoFactorEnabled", "LockoutEnd", "LockoutEnabled", "AccessFailedCount",
            "RefreshToken", "RefreshTokenExpiryTime",
        };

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
        public async Task<UserGridData> GetUsersOnRole([FromBody] UserSearchData userSearchData, CancellationToken ct = default)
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
                UserDataDetail d = await GetUserData(userData1, ct);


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
        public async Task<UserGridData> QueryUsers([FromBody] UserQueryData userQueryData, CancellationToken ct = default)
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
                        rm = await IsInAnyRole(oneUser.UserName ?? "", roleArray.ToList(), ct);
                    }
                    else
                    {
                        rm = await IsInAllRole(oneUser.UserName ?? "", roleArray.ToList(), ct);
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
                        rm = await UserHasClaimAny(oneUser.UserName ?? "", lClaim, ct);
                    }
                    else
                    {
                        rm = await UserHasClaimAll(oneUser.UserName ?? "", lClaim, ct);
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
                UserDataDetail d = await GetUserData(userData1, ct);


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

        public List<Custom_IdentityUser> QueryUsersForUpdate([FromBody] UserQueryData userQueryData, CancellationToken ct = default)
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
                            rm = IsInAnyRole(oneUser.UserName ?? "", roleArray.ToList(), ct).Result;
                        }
                        else
                        {
                            rm = IsInAllRole(oneUser.UserName ?? "", roleArray.ToList(), ct).Result;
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
                            rm = UserHasClaimAny(oneUser.UserName ?? "", lClaim, ct).Result;
                        }
                        else
                        {
                            rm = UserHasClaimAll(oneUser.UserName ?? "", lClaim, ct).Result;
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
                    UserDataDetail d = GetUserData(userData1, ct).Result;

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
        /// <param name="user">Custom_IdentityUser to replace</param>
        /// <returns>Result_Model</returns>
        /// <remarks>回傳訊息: 0,更新帳號成功, 1 更新帳號出錯</remarks>
        [HttpPost]
        [Trace]
        [Authorize(Roles = "uu")]
        public async Task<Result_Model> UpdateUser(Custom_IdentityUser user, CancellationToken ct = default)
        {
            string? currentUerName = User?.Identity?.Name;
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
                if (user is null || string.IsNullOrWhiteSpace(user.Id))
                {
                    result.errorCode = "1";
                    result.message = "更新帳號出錯：缺少使用者 Id。";
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }

                var v1 = await _userManager.FindByIdAsync(user.Id);
                if (v1 is null)
                {
                    result.errorCode = "1";
                    result.message = $"更新帳號出錯：找不到使用者（Id={user.Id}）。";
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }

                var type = v1.GetType();
                var properties = type.GetProperties();

                var type_user = user.GetType();
                var properties_user = type_user.GetProperties();

                foreach (var p in properties)
                {
                    // 受保護欄位一律跳過 - 見 _updateUserProtectedFields 的說明。
                    if (_updateUserProtectedFields.Contains(p.Name))
                    {
                        continue;
                    }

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
                            var r = await AddUserRole(uD, ct);
                            if (r.errorCode != "0")
                            {
                                throw new InvalidOperationException($"指派角色失敗：{r.message}");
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
                            var r = await AddUserClaim(uD, ct);
                            if (r.errorCode != "0")
                            {
                                throw new InvalidOperationException($"指派宣告(Claim)失敗：{r.message}");
                            }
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
            catch (Exception ex)
            {
                _logger.Error(ex);
                result.errorCode = "1";
                result.message = $"更新帳號出錯：{ex.Message}";
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            //if (result.errorCode == "0") _trace.Index2 = "Modify Authorization";
            return result;
        }
        [HttpPost]
        [AllowAnonymous] // TODO(security): confirm this is intentional - see review notes. Every other
                          // mutating AccountController action that was audited alongside this one is also
                          // [AllowAnonymous], so this isn't a one-off slip in THIS method, but combined with
                          // the unconditional RemoveFromRolesAsync/RemoveClaimsAsync below (replace-the-
                          // whole-set semantics, matching UserManagement.razor's EditRoles/EditClaims UI),
                          // ANY unauthenticated caller who knows/guesses a UserName can currently wipe that
                          // user's roles/claims and rewrite Uname/Companycode with no login at all.
        [Trace]
        public async Task<Result_Model> UpdateUser2(string? RoleStr, string? ClaimStr, Custom_IdentityUser user_new, CancellationToken ct = default) //20250117_David
        {
            string? currentUerName = User?.Identity?.Name;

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
            result.message = "更新帳號成功...";

            try
            {
                if (user_new is null || string.IsNullOrWhiteSpace(user_new.UserName))
                {
                    result.errorCode = "1";
                    result.message = "更新帳號出錯：缺少使用者 UserName。";
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }

                var user_old = await _userManager.FindByNameAsync(user_new.UserName); //20250117_David
                if (user_old is null)
                {
                    result.errorCode = "1";
                    result.message = $"更新帳號出錯：找不到使用者（UserName={user_new.UserName}）。";
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }

                // 只有這兩個欄位開放經由本端點整批覆寫 - 直接指定，不透過反射掃描兩個物件的全部屬性
                // (原先的雙層 foreach 只是為了找出這兩個同名欄位，換成直接指定後行為完全相同，但不必再
                // 承擔「未來如果 Custom_IdentityUser 新增欄位，就會被這段反射邏輯意外一併覆寫」的風險 -
                // 這正是 UpdateUser() 原本發生的問題，見該方法的檢查記錄)。
                user_old.Uname = user_new.Uname; //20250117_David
                user_old.Companycode = user_new.Companycode; //20250117_David

                _context.Entry(user_old).State = EntityState.Modified; //20250114_David
                await _userManager.UpdateAsync(user_old);

                //- Detail -
                //-- 使用者角色：RoleStr 代表「這個使用者應有的完整角色清單」，不是增量 - 因此一律先清除
                //   現有角色，RoleStr 留空代表「這個使用者現在沒有任何角色」(UserManagement.razor 的
                //   EditRoles 文字方塊就是以此語意設計：編輯時預先帶入目前角色，清空再送出即代表移除)。
                var allRoles = await _userManager.GetRolesAsync(user_old);
                await _userManager.RemoveFromRolesAsync(user_old, allRoles);

                if (!string.IsNullOrEmpty(RoleStr))
                {
                    InputUserDt uD = new()
                    {
                        uid = user_new.Uid, //20250117_David
                        UserName = user_new.UserName,
                        roles = RoleStr
                    };
                    var r = await AddUserRole2(uD, ct); //20250117_David
                    if (r.errorCode != "0")
                    {
                        throw new InvalidOperationException($"指派角色失敗：{r.message}");
                    }
                }

                //-- 使用者聲明：同上，ClaimStr 也代表完整清單，一律先清除現有聲明。
                var allClaims = await _userManager.GetClaimsAsync(user_old);
                await _userManager.RemoveClaimsAsync(user_old, allClaims);

                if (!string.IsNullOrEmpty(ClaimStr))
                {
                    InputUserDt uD2 = new()
                    {
                        uid = user_new.Uid, //20250117_David
                        UserName = user_new.UserName,
                        type = "", //20250117_David
                        value = "", //20250117_David
                        claims = "" + ClaimStr //20250117_David
                    };
                    var r2 = await AddUserClaim2(uD2, ct); //20250117_David
                    if (r2.errorCode != "0")
                    {
                        throw new InvalidOperationException($"指派宣告(Claim)失敗：{r2.message}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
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
        [Authorize(Roles = "uu")]
        public async Task<string> UpdateUserPending(Custom_IdentityUser user, CancellationToken ct = default)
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
                var rm = await EnableLockoutAccounts(userQueryData, "30230312123000 + 08:00", null, ct);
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
        [Authorize(Roles = "uu")]
        public async Task<Result_Model> DiscardUpdateUserPending(string strPendingResult, CancellationToken ct = default)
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
                await DisableLockoutAccounts(userQueryData, ct);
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
        [Authorize(Roles = "uu")]
        public async Task<Result_Model> ApproveUpdateUserPending(string strPendingResult, CancellationToken ct = default)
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


            var result = await UpdateUser(user, ct);
            if (result.errorCode == "0")
            {
                UserQueryData userQueryData = new();
                userQueryData.UserName = user.UserName;
                await DisableLockoutAccounts(userQueryData, ct);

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
        public async Task<StringList_Result_Model> GetUpdatePendingUser(DateTimeRange dtRange, CancellationToken ct = default)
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
        public async Task<UserGridData> GetAllUsers(CancellationToken ct = default)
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
                    UserDataDetail d = await GetUserData(userData, ct);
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
        [Authorize(Roles = "uu")]
        public async Task<Result_Model> AddUser([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> AddUser2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David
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
        public async Task<string> ActionPending([FromBody] InputUserDt userData, long nMode, CancellationToken ct = default)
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
        [Authorize(Roles = "uu")]
        public async Task<Result_Model> ApproveActionPending([FromBody] string strPendingResult, long nMode, CancellationToken ct = default)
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


            var result = await AddUser(inputuser, ct);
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
        public async Task<StringList_Result_Model> GetActionPending(DateTimeRange dtRange, long nMode, CancellationToken ct = default)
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
        public async Task<Result_Model> DiscardActionPending([FromBody] string strPendingResult, long nMode, CancellationToken ct = default)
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
        public async Task<UserDataDetail> GetUserData([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> DeleteUser([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        private async Task<Result_Model> _AddUserRole([FromBody] InputUserDt userData, CancellationToken ct = default)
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
                        bool permit = await SectionPermit("AddRoles", role, ct);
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
        private async Task<Result_Model> _AddUserRole2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David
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
                        bool permit = await SectionPermit("AddRoles", role, ct);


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
        public async Task<Result_Model> EditUserPass([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public List<ComboboxData> GetRoles(CancellationToken ct = default)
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
        public async Task<List<string>> GetUserRoles([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<List<ComboboxData>> GetDetailedUserRoles([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> AddRole([FromBody] InputUserDt userData, CancellationToken ct = default)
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
                    bool permit = await SectionPermit("AddRoles", role, ct);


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
        public async Task<Result_Model> AddUserRole([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> AddUserRole2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David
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
        public async Task<Result_Model> DeleteRole([FromBody] InputUserDt userData, CancellationToken ct = default)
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
                        bool permit = await SectionPermit("DeleteRoles", roleOne, ct);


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
        public async Task<Result_Model> RemoveUserRole([FromBody] InputUserDt userData, CancellationToken ct = default)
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
                            bool permit = await SectionPermit("DeleteRoles", r, ct);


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
        public List<ComboboxData> GetClaimTypes(CancellationToken ct = default)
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
        public async Task<List<ComboboxData>> GetRoleClaims([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<List<ComboboxData>> GetUserClaims([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> AddRoleClaim([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> AddUserClaim([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> AddUserClaim2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David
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
        public async Task<Result_Model> RemoveRoleClaim([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        public async Task<Result_Model> RemoveUserClaim([FromBody] InputUserDt userData, CancellationToken ct = default)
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
        private async Task<bool> SectionPermit(string section = "AddRoles", string roleToAdd = "", CancellationToken ct = default)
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

                        var re = await IsInAnyRole(null, roleNames, ct);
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
        public async Task<Result_Model> EnableLockoutAccounts([FromBody] UserQueryData userQueryData, string? EndDatetime, string? format = null, CancellationToken ct = default)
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

                var listUsers = QueryUsersForUpdate(userQueryData, ct);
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
        public async Task<Result_Model> DisableLockoutAccounts([FromBody] UserQueryData userQueryData, CancellationToken ct = default)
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
                var listUsers = QueryUsersForUpdate(userQueryData, ct);
                
                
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
        public Result_Model HasClaim(string type, string value, CancellationToken ct = default)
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
        public List<string> AllClaimTypes(CancellationToken ct = default)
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
        public async Task<Result_Model> IsInAnyRole(string? userName, [FromBody] List<string> roleNames, CancellationToken ct = default)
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
        public async Task<Result_Model> IsInAllRole(string? userName, [FromBody] List<string> roleNames, CancellationToken ct = default)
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
        public async Task<Result_Model> HasClaimAny([FromBody] List<OneClaim> claims, CancellationToken ct = default)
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
        public async Task<Result_Model> HasClaimAll([FromBody] List<OneClaim> claims, CancellationToken ct = default)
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
        public async Task<Result_Model> UserHasClaim(string? username, string type, string value, CancellationToken ct = default)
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
        public async Task<string> GetUserClaim(string? username, string type, CancellationToken ct = default)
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
        public async Task<Result_Model> UserHasClaimAny(string? username, [FromBody] List<OneClaim> claims, CancellationToken ct = default)
        {
            Result_Model result = new Result_Model();
            result.errorCode = "0";
            result.message = "成功";
            foreach (var claim in claims)
            {
                var r = await UserHasClaim(username, claim.Type, claim.Value, ct);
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
        public async Task<Result_Model> UserHasClaimAll(string? username, [FromBody] List<OneClaim> claims, CancellationToken ct = default)
        {
            Result_Model result = new Result_Model();
            result.errorCode = "1";
            result.message = "失敗";

            foreach (var claim in claims)
            {
                var r = await UserHasClaim(username, claim.Type, claim.Value, ct);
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

        /// <summary>Resolves which user a custodial-signing / check-account-binding action under this
        /// controller should operate on. Every action here only requires [Authorize] (any logged-in
        /// user) - there is no extra role/privilege check needed to target a different username; the
        /// only requirement is that the target actually be a real registered user. If
        /// <paramref name="username"/> is null/empty/whitespace, or doesn't resolve to a real registered
        /// user, this falls back to the CALLER'S OWN account rather than failing - per explicit
        /// instruction, an invalid/unregistered username should never block the caller, it only ever
        /// redirects who they act as when it resolves to someone real.</summary>
        private async Task<(Custom_IdentityUser? ActingUser, ActionResult? Error)> ResolveActingUserAsync(string? username)
        {
            string? callerUserName = User?.Identity?.Name;
            if (string.IsNullOrEmpty(callerUserName))
            {
                return (null, BadRequest("找不到目前登入的使用者。"));
            }

            Custom_IdentityUser? self = await _userManager.FindByNameAsync(callerUserName);
            if (self == null)
            {
                return (null, BadRequest("找不到目前登入的使用者。"));
            }

            string trimmedUsername = username?.Trim() ?? "";
            if (trimmedUsername.Length == 0 || string.Equals(trimmedUsername, callerUserName, StringComparison.OrdinalIgnoreCase))
            {
                return (self, null);
            }

            Custom_IdentityUser? target = await _userManager.FindByNameAsync(trimmedUsername);
            return (target ?? self, null);
        }

        /// <summary>Checks whether <paramref name="username"/> is a real registered NIAdminV1 user -
        /// used by ApiTestClientBlazor's 憑證代管簽章設定 page to validate its "UserName（代操作對象）"
        /// field and warn/revert client-side before anything is sent. This is purely a convenience check
        /// for that UI; ResolveActingUserAsync (used by the actual binding endpoints) always falls back
        /// to the caller's own account on an invalid username regardless of whether this was called
        /// first, so skipping this check changes nothing about what those endpoints actually do.</summary>
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<bool>> UserExists(string username, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(username)) return Ok(false);
            Custom_IdentityUser? user = await _userManager.FindByNameAsync(username.Trim());
            return Ok(user != null);
        }

        /// <summary>
        /// 將 .pfx 憑證匯入（安裝）到伺服器的憑證存放區，並回傳其指紋 (Thumbprint)。
        /// </summary>
        /// <param name="pfxBytes">.pfx 憑證檔案的位元組內容</param>
        /// <param name="password">.pfx 的保護密碼</param>
        /// <param name="storeName">目標憑證存放區，預設為 My（個人）</param>
        /// <param name="storeLocation">目標存放區位置，預設為 CurrentUser</param>
        /// <param name="exportable">是否允許私鑰之後被匯出，預設為 true</param>
        /// <param name="username">欲綁定的目標使用者帳號；留空則綁定目前登入的使用者。若填入的帳號不是
        /// 真實已註冊的使用者，會自動改綁定目前登入的使用者（見 ResolveActingUserAsync）。</param>
        /// <returns>匯入憑證的 Thumbprint</returns>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<string>> ImportPfxToStore(
            [FromBody] byte[] pfxBytes,
            string password,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool exportable = true,
            string? username = null,
            CancellationToken ct = default)
        {
            try
            {
                string thumbprint = await Task.Run(() =>
                    PfxExporter.ImportPfxToStore(pfxBytes, password, storeName, storeLocation, exportable), ct);

                // 將指紋存入 AspNetUserTokens（Name = "ECheck"），對應目標使用者（預設為目前登入的使用者 -
                // 見 ResolveActingUserAsync）
                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                await _userManager.SetAuthenticationTokenAsync(actingUser!, "NIAdminV1", "ECheck", thumbprint);

                SaveTrace(0, "匯入憑證成功");
                return Ok(thumbprint);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                SaveTrace(9, "匯入憑證失敗");
                return BadRequest("匯入憑證失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 以 NIDictionary 中目前設定的「父憑證」(volumn="CustodialSigningParentCert"，field="Thumbprint" -
        /// 見 NIDictionariesController 的 HSET/HGET，由 ApiTestClientBlazor 的「父憑證設定」畫面寫入)
        /// 作為簽發者，自動產生一張新的子憑證並匯入本伺服器的憑證存放區（見
        /// <see cref="NIECheckCommon.Common.PfxExporter.CreateChildCertificateInStore"/>），然後把子憑證
        /// 的指紋記錄到目前登入使用者名下（AspNetUserTokens, LoginProvider="NIAdminV1", Name="ECheck"），
        /// 供後續 <see cref="SignString"/> / <see cref="SignStringMul"/> 代管簽章使用。等同於「自動版」的
        /// <see cref="ImportPfxToStore"/>：不需要使用者自備 .pfx 檔案，直接用系統既有的父憑證簽發。
        /// </summary>
        /// <returns>新產生子憑證的 Thumbprint</returns>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<string>> CreateChildCertificateFromParentAndBind(string? username = null, CancellationToken ct = default)
        {
            try
            {
                string? parentThumbprint = await _dictionary.HGET("CustodialSigningParentCert", "Thumbprint");
                if (string.IsNullOrEmpty(parentThumbprint))
                {
                    return BadRequest("尚未設定父憑證，請先於「父憑證設定」匯入並設定父憑證。");
                }

                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                // 子憑證主體名稱帶入使用者名稱與時間戳記，方便日後在憑證存放區內辨識是哪個使用者、
                // 何時由哪張父憑證簽發的；密碼僅在 CreateChildCertificateInStore 內部的 PFX 匯出/匯入
                // 一輪中暫用（合併私鑰、改以 PersistKeySet 寫入金鑰儲存區），不對外回傳、不持久保存。
                string childSubjectName = $"CN={currentUser.UserName}-ECheck-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
                string childPfxPassword = Guid.NewGuid().ToString("N");

                string thumbprint = await Task.Run(() =>
                    PfxExporter.CreateChildCertificateInStore(parentThumbprint, childSubjectName, childPfxPassword), ct);

                await _userManager.SetAuthenticationTokenAsync(currentUser, "NIAdminV1", "ECheck", thumbprint);
                // 連同主體名稱一併記錄（Name="ECheckSubject"），供 ApiTestClientBlazor 的畫面顯示用途 -
                // 手動 ImportPfxToStore 流程則是由前端直接讀取使用者上傳的 .pfx 本身的 Subject 寫入此欄位。
                await _userManager.SetAuthenticationTokenAsync(currentUser, "NIAdminV1", "ECheckSubject", childSubjectName);

                SaveTrace(0, "以父憑證自動產生並代管子憑證成功");
                return Ok(thumbprint);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                SaveTrace(9, "以父憑證自動產生子憑證失敗");
                return BadRequest("自動產生子憑證失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 使用 <see cref="ImportPfxToStore"/> 匯入並存於目前使用者名下（AspNetUserTokens, LoginProvider="NIAdminV1", Name="ECheck"）
        /// 的憑證指紋，對傳入字串進行 PKCS#7 簽章，並回傳 Base64 編碼的簽章結果。
        /// </summary>
        /// <param name="toBeSign">欲簽章的原始字串</param>
        /// <returns>Base64 編碼的 PKCS#7 簽章字串</returns>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<string>> SignString([FromBody] SignStringRequest request, CancellationToken ct = default)
        {
            try
            {
                string? currentUserName = User?.Identity?.Name;
                if (string.IsNullOrEmpty(currentUserName))
                {
                    return BadRequest("找不到目前登入的使用者。");
                }

                Custom_IdentityUser? currentUser = await _userManager.FindByNameAsync(currentUserName);
                if (currentUser == null)
                {
                    return BadRequest("找不到目前登入的使用者。");
                }

                string? thumbprint = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", "ECheck");
                if (string.IsNullOrEmpty(thumbprint))
                {
                    return BadRequest("尚未匯入憑證，請先呼叫 ImportPfxToStore。");
                }

                var (stepUpAllowed, stepUpError) = await EnforceStepUpIfEnrolledAsync(currentUser, request.IntentId, request.ToBeSign, ct);
                if (!stepUpAllowed)
                {
                    return BadRequest(stepUpError);
                }

                // detached: false - the signed envelope must embed the original content so that
                // downstream consumers (e.g. NIBankECheck's SendCheck, via TransData.ToUserSignedInfo /
                // Pkcs7ContentExtractor.Extract) can recover the original payload straight from the
                // PKCS#7 blob itself, without the caller separately keeping and re-supplying toBeSign.
                string signature = await Task.Run(() =>
                    Pkcs7Signer.SignBase64WithCertificateFromStore(request.ToBeSign, thumbprint, detached: false), ct);

                SaveTrace(0, "簽章成功");
                return Ok(signature);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                SaveTrace(9, "簽章失敗");
                return BadRequest("簽章失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 在既有的 PKCS#7 Base64 簽章字串上，以目前使用者名下（AspNetUserTokens, LoginProvider="NIAdminV1", Name="ECheck"）
        /// 的憑證追加一個簽章（多重簽署 / Co-signing），並回傳重新編碼後的 Base64 PKCS#7 字串。
        /// </summary>
        /// <param name="request">Pkcs7Base64: 既有的 PKCS#7 Base64 字串；ToBeSign: 原始被簽章的字串內容（detached 簽章需與原簽章時相同）</param>
        /// <returns>追加簽章後的 Base64 PKCS#7 字串</returns>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<string>> SignStringMul([FromBody] SignMulRequest request, CancellationToken ct = default)
        {
            try
            {
                string? currentUserName = User?.Identity?.Name;
                if (string.IsNullOrEmpty(currentUserName))
                {
                    return BadRequest("找不到目前登入的使用者。");
                }

                Custom_IdentityUser? currentUser = await _userManager.FindByNameAsync(currentUserName);
                if (currentUser == null)
                {
                    return BadRequest("找不到目前登入的使用者。");
                }

                string? thumbprint = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", "ECheck");
                if (string.IsNullOrEmpty(thumbprint))
                {
                    return BadRequest("尚未匯入憑證，請先呼叫 ImportPfxToStore。");
                }

                var (stepUpAllowed, stepUpError) = await EnforceStepUpIfEnrolledAsync(currentUser, request.IntentId, request.ToBeSign, ct);
                if (!stepUpAllowed)
                {
                    return BadRequest(stepUpError);
                }

                // detached: false - must match SignString's own detached:false above, since the
                // existing Pkcs7Base64 being added to here was itself produced non-detached; decoding it
                // as detached would fail (or silently mis-decode).
                string signature = await Task.Run(() =>
                    Pkcs7Signer.AddSignatureWithCertificateFromStore(request.Pkcs7Base64, request.ToBeSign, thumbprint, detached: false), ct);

                SaveTrace(0, "加簽成功");
                return Ok(signature);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                SaveTrace(9, "加簽失敗");
                return BadRequest("加簽失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 讀取目前登入使用者名下代管(綁定)憑證（AspNetUserTokens, LoginProvider="NIAdminV1", Name="ECheck"）
        /// 的狀態：指紋、到期時間（NotAfter）、是否已過期。尚未匯入憑證時 Thumbprint/NotAfter 皆為 null，
        /// IsExpired 為 false（沒有憑證就無所謂「到期」，呼叫端應改以 Thumbprint 是否為 null 判斷「尚未
        /// 設定」）。供 ApiTestClientBlazor 判斷是否要隱藏/停用需要有效代管憑證才能用的功能（例如
        /// 「用戶端簽章」選單項目）。
        /// </summary>
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<CertStatusResult>> GetCertStatus(string? username = null, CancellationToken ct = default)
        {
            try
            {
                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                string? thumbprint = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", "ECheck");
                if (string.IsNullOrEmpty(thumbprint))
                {
                    return Ok(new CertStatusResult(null, null, false));
                }

                DateTime? notAfter = await Task.Run(() => Pkcs7Signer.GetCertificateNotAfterFromStore(thumbprint), ct);
                bool isExpired = notAfter.HasValue && notAfter.Value < DateTime.Now;

                return Ok(new CertStatusResult(thumbprint, notAfter, isExpired));
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest("讀取憑證狀態失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 將一個具名設定值存入目前登入使用者的 AspNetUserTokens（LoginProvider="NIAdminV1"），可用於
        /// 如 payingBkCod（提示銀行代碼）、drwrAcctNo（發票人帳號）等代管簽章相關參數。
        /// </summary>
        /// <param name="name">設定值名稱（AspNetUserTokens 的 Name 欄位）</param>
        /// <param name="value">設定值內容</param>
        /// <returns>儲存後的設定值</returns>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<string>> SaveUserSetting(string name, [FromBody] string value, string? username = null, CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    return BadRequest("name 不得為空。");
                }

                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                await _userManager.SetAuthenticationTokenAsync(currentUser, "NIAdminV1", name, value);

                SaveTrace(0, "儲存設定成功");
                return Ok(value);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                SaveTrace(9, "儲存設定失敗");
                return BadRequest("儲存設定失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 讀取目前登入使用者的 AspNetUserTokens（LoginProvider="NIAdminV1"）中，指定 Name 的設定值。
        /// </summary>
        /// <param name="name">設定值名稱（AspNetUserTokens 的 Name 欄位）</param>
        /// <returns>設定值內容；若尚未設定則回傳空字串</returns>
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<string>> GetUserSetting(string name, string? username = null, CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    return BadRequest("name 不得為空。");
                }

                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                string? value = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", name);

                return Ok(value ?? "");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest("讀取設定失敗: " + ex.Message);
            }
        }

        private const string CheckAccountTokenPrefix = "CheckAccount:";
        private const string PayeeOnlyCheckAccountTokenInfix = "PAYEE:";
        private const string DefaultCheckAccountTokenName = "DefaultCheckAccount";

        /// <summary>
        /// 組出 AspNetUserTokens 的 Name。payingBkCod 有值時沿用既有、未曾改變過的 2 段格式
        /// "CheckAccount:{payingBkCod}:{drwrAcctNo}"，確保既有（本次異動之前即已存在）的綁定資料在
        /// Delete/SetDefault 時仍能以同樣方式還原出同一個 Name 來比對 - 絕不能因為新增了 payeeBkCod 就改動
        /// 這個既有格式。只有 payingBkCod 為 null/空值（僅供提示(執票人)用途的綁定，依 CheckAccountInfoDBs
        /// 的資料不變式該帳戶不可作為付款(發票人)帳戶使用）時，才改用新的 "CheckAccount:PAYEE:{payeeBkCod}:
        /// {drwrAcctNo}" 格式，與既有格式不會互相碰撞（payingBkCod 一律是數字代碼，不會是 "PAYEE"）。
        /// </summary>
        private static string BuildCheckAccountTokenName(string? payingBkCod, string? payeeBkCod, string drwrAcctNo)
            => !string.IsNullOrWhiteSpace(payingBkCod)
                ? $"{CheckAccountTokenPrefix}{payingBkCod}:{drwrAcctNo}"
                : $"{CheckAccountTokenPrefix}{PayeeOnlyCheckAccountTokenInfix}{payeeBkCod}:{drwrAcctNo}";

        /// <summary>
        /// 儲存於 AspNetUserTokens 中，單一支票帳戶綁定的 Value JSON 內容（Name 本身已經是
        /// "CheckAccount:{payingBkCod}:{drwrAcctNo}" 或 "CheckAccount:PAYEE:{payeeBkCod}:{drwrAcctNo}"，
        /// 這裡仍重複存一份 payingBkCod/payeeBkCod/drwrAcctNo，讓讀取端不需要自己解析 Name 字串）。payeeBkCod
        /// 為既有資料（本次異動之前即已存在）所沒有的新欄位，缺省為 null，解析舊資料時會沿用這個預設值。
        /// </summary>
        private record CheckAccountBindingValue(string? payingBkCod, string drwrAcctNo, string? drwr, string? drwrPlace, string? payeeBkCod = null);

        /// <summary>SaveCheckAccountBinding 的請求：代表使用者綁定的其中一個支票帳戶（drwrAcctNo 為必填；
        /// payingBkCod 與 payeeBkCod 至少需提供一項 - 與 CheckAccountInfoDBs 的資料不變式一致：payingBkCod
        /// 為 null/空值代表該筆不可作為付款(發票人)帳戶使用，payeeBkCod 為 null/空值代表該筆不可作為提示
        /// (執票人)帳戶使用）。drwr/drwrPlace 會一併存入，供之後呼叫 NIBankECheck 的 EnsureCheckAccountInfoDB
        /// 使用；setAsDefault 為 true 時，會把這個帳戶設為使用者目前的預設/使用中帳戶。</summary>
        public record SaveCheckAccountBindingRequest(string? payingBkCod, string drwrAcctNo, string? drwr, string? drwrPlace, bool setAsDefault = false, string? payeeBkCod = null);

        /// <summary>單一已綁定的支票帳戶。IsDefault 表示這是否為使用者目前的預設/使用中帳戶。</summary>
        public record CheckAccountBinding(string? payingBkCod, string drwrAcctNo, string? drwr, string? drwrPlace, bool isDefault, string? payeeBkCod = null);

        /// <summary>GetCertStatus 的回應：目前登入使用者名下代管(綁定)憑證的狀態。Thumbprint 為 null
        /// 代表尚未匯入/綁定憑證；此時 NotAfter 亦為 null，IsExpired 固定為 false（沒有憑證就無所謂
        /// 「到期」）。</summary>
        public record CertStatusResult(string? Thumbprint, DateTime? NotAfter, bool IsExpired);

        /// <summary>
        /// 新增或更新目前登入使用者的一個支票帳戶綁定（以 payingBkCod+drwrAcctNo 為鍵，存入
        /// AspNetUserTokens，Name="CheckAccount:{payingBkCod}:{drwrAcctNo}"）。使用者可綁定多個支票帳戶 -
        /// 這與舊的單一 "payingBkCod"/"drwrAcctNo" 設定值（SaveUserSetting）是不同機制，彼此不互相同步，
        /// 僅供「憑證代管簽章設定」頁的多帳戶清單使用。
        ///
        /// setAsDefault 為 true，或這是使用者目前唯一的一個綁定時，會同時把 "DefaultCheckAccount" 指標
        /// token 設為這個帳戶的鍵，做為其他頁面/流程預設使用的帳戶。
        /// </summary>
        /// <param name="request">payingBkCod 與 drwrAcctNo 皆為必填；drwr/drwrPlace 可為 null。</param>
        /// <returns>儲存後的綁定內容（含是否為目前的預設帳戶）。</returns>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<CheckAccountBinding>> SaveCheckAccountBinding(SaveCheckAccountBindingRequest request, string? username = null, CancellationToken ct = default)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.drwrAcctNo))
                {
                    return BadRequest("drwrAcctNo 為必填。");
                }

                bool hasPayingBkCod = !string.IsNullOrWhiteSpace(request.payingBkCod);
                bool hasPayeeBkCod = !string.IsNullOrWhiteSpace(request.payeeBkCod);
                if (!hasPayingBkCod && !hasPayeeBkCod)
                {
                    return BadRequest("payingBkCod 與 payeeBkCod 至少需提供一項。");
                }

                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                string tokenName = BuildCheckAccountTokenName(request.payingBkCod, request.payeeBkCod, request.drwrAcctNo);

                bool hadNoBindingsBefore = !await _context.UserTokens.AnyAsync(t =>
                    t.UserId == currentUser.Id && t.LoginProvider == "NIAdminV1" && t.Name.StartsWith(CheckAccountTokenPrefix), ct);

                var value = new CheckAccountBindingValue(request.payingBkCod, request.drwrAcctNo, request.drwr, request.drwrPlace, request.payeeBkCod);
                await _userManager.SetAuthenticationTokenAsync(currentUser, "NIAdminV1", tokenName, JsonConvert.SerializeObject(value));

                bool isDefault = request.setAsDefault || hadNoBindingsBefore;
                if (isDefault)
                {
                    await _userManager.SetAuthenticationTokenAsync(currentUser, "NIAdminV1", DefaultCheckAccountTokenName, tokenName);
                }
                else
                {
                    string? currentDefault = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", DefaultCheckAccountTokenName);
                    isDefault = currentDefault == tokenName;
                }

                SaveTrace(0, "儲存支票帳戶綁定成功");
                return Ok(new CheckAccountBinding(request.payingBkCod, request.drwrAcctNo, request.drwr, request.drwrPlace, isDefault, request.payeeBkCod));
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                SaveTrace(9, "儲存支票帳戶綁定失敗");
                return BadRequest("儲存支票帳戶綁定失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 讀取目前登入使用者所有已綁定的支票帳戶（AspNetUserTokens 中 Name 以 "CheckAccount:" 開頭的
        /// token），並標示哪一個是目前的預設/使用中帳戶（"DefaultCheckAccount" 指標 token）。
        /// </summary>
        /// <returns>已綁定的支票帳戶清單（可能為空清單）。</returns>
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<List<CheckAccountBinding>>> GetCheckAccountBindings(string? username = null, CancellationToken ct = default)
        {
            try
            {
                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                string? defaultTokenName = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", DefaultCheckAccountTokenName);

                var tokens = await _context.UserTokens
                    .Where(t => t.UserId == currentUser.Id && t.LoginProvider == "NIAdminV1" && t.Name.StartsWith(CheckAccountTokenPrefix))
                    .ToListAsync(ct);

                var result = new List<CheckAccountBinding>();
                foreach (var token in tokens)
                {
                    if (string.IsNullOrEmpty(token.Value)) continue;

                    CheckAccountBindingValue? value;
                    try
                    {
                        value = JsonConvert.DeserializeObject<CheckAccountBindingValue>(token.Value);
                    }
                    catch
                    {
                        continue; // 忽略格式異常的舊資料
                    }
                    if (value == null) continue;

                    result.Add(new CheckAccountBinding(value.payingBkCod, value.drwrAcctNo, value.drwr, value.drwrPlace, token.Name == defaultTokenName, value.payeeBkCod));
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest("讀取支票帳戶綁定失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 移除目前登入使用者的一個支票帳戶綁定。若該帳戶正是目前的預設/使用中帳戶，"DefaultCheckAccount"
        /// 指標也會被一併清除（不會自動改指到其他帳戶，由前端提示使用者重新選擇）。
        /// </summary>
        /// <param name="payingBkCod">要移除的綁定的付款行代號。</param>
        /// <param name="drwrAcctNo">要移除的綁定的發票人帳號。</param>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult> DeleteCheckAccountBinding(string? payingBkCod, string drwrAcctNo, string? payeeBkCod = null, string? username = null, CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(drwrAcctNo) || (string.IsNullOrWhiteSpace(payingBkCod) && string.IsNullOrWhiteSpace(payeeBkCod)))
                {
                    return BadRequest("drwrAcctNo 為必填；payingBkCod 與 payeeBkCod 至少需提供一項（須與新增時提供的一致，才能定位到同一筆綁定）。");
                }

                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                string tokenName = BuildCheckAccountTokenName(payingBkCod, payeeBkCod, drwrAcctNo);
                await _userManager.RemoveAuthenticationTokenAsync(currentUser, "NIAdminV1", tokenName);

                string? defaultTokenName = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", DefaultCheckAccountTokenName);
                if (defaultTokenName == tokenName)
                {
                    await _userManager.RemoveAuthenticationTokenAsync(currentUser, "NIAdminV1", DefaultCheckAccountTokenName);
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest("刪除支票帳戶綁定失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 將目前登入使用者的其中一個已綁定支票帳戶設為預設/使用中帳戶。該帳戶必須已經是已綁定的其中一個，
        /// 否則回傳 400。
        /// </summary>
        /// <param name="payingBkCod">要設為預設的綁定的付款行代號。</param>
        /// <param name="drwrAcctNo">要設為預設的綁定的發票人帳號。</param>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult> SetDefaultCheckAccountBinding(string? payingBkCod, string drwrAcctNo, string? payeeBkCod = null, string? username = null, CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(drwrAcctNo) || (string.IsNullOrWhiteSpace(payingBkCod) && string.IsNullOrWhiteSpace(payeeBkCod)))
                {
                    return BadRequest("drwrAcctNo 為必填；payingBkCod 與 payeeBkCod 至少需提供一項（須與新增時提供的一致，才能定位到同一筆綁定）。");
                }

                var (actingUser, actingUserError) = await ResolveActingUserAsync(username);
                if (actingUserError != null) return actingUserError;
                Custom_IdentityUser currentUser = actingUser!;

                string tokenName = BuildCheckAccountTokenName(payingBkCod, payeeBkCod, drwrAcctNo);
                string? existingValue = await _userManager.GetAuthenticationTokenAsync(currentUser, "NIAdminV1", tokenName);
                if (existingValue == null)
                {
                    return BadRequest("找不到對應的支票帳戶綁定，請先新增。");
                }

                await _userManager.SetAuthenticationTokenAsync(currentUser, "NIAdminV1", DefaultCheckAccountTokenName, tokenName);
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest("設定預設支票帳戶失敗: " + ex.Message);
            }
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

        /// <summary>
        /// <see cref="SignString"/> 的輸入模型：欲代管簽章的原始字串，以及（若此帳號已註冊 Passkey/
        /// Face ID）簽章前已完成 Face ID/Touch ID 驗證之 SigningIntent（見
        /// PasskeyController.BeginSigningIntent/VerifySigningIntent，與
        /// PasskeyService.RunStepUpSigningAsync）。尚未註冊 Passkey 的帳號可省略 IntentId，維持現有
        /// 流程（EnforceStepUpIfEnrolledAsync 見下）。
        /// </summary>
        public class SignStringRequest
        {
            [Required]
            public string ToBeSign { get; set; } = "";
            public Guid? IntentId { get; set; }
        }

        /// <summary>
        /// <see cref="SignStringMul"/> 的輸入模型：對既有的 PKCS#7 Base64 字串追加一個簽章。
        /// </summary>
        public class SignMulRequest
        {
            /// <summary>既有的 PKCS#7 Base64 字串</summary>
            [Required]
            public string Pkcs7Base64 { get; set; } = "";
            /// <summary>原始被簽章的字串內容（detached 簽章需與原簽章時完全相同）</summary>
            [Required]
            public string ToBeSign { get; set; } = "";
            /// <summary>同 <see cref="SignStringRequest.IntentId"/>。</summary>
            public Guid? IntentId { get; set; }
        }

        /// <summary>Server-side half of the Face ID/Touch ID/Windows Hello step-up gate for
        /// SignString/SignStringMul. Mirrors the client's own soft-gate
        /// (PasskeyService.RunStepUpSigningAsync): a user with NO registered passkey is waved
        /// through unconditionally (Allowed=true) - same "offer step-up, or fall back to today's
        /// flow" intent PasskeyController.HasPasskey's doc comment describes. Once a user HAS
        /// registered a passkey, this becomes mandatory: intentId must point at a SigningIntent
        /// for this exact user that is Status==Verified, not expired, and whose DocumentHash
        /// matches a fresh SHA-256 of toBeSign - i.e. the same content the browser hashed when
        /// the user approved via biometrics/PIN must be the exact content reaching
        /// Pkcs7Signer here, not something swapped in afterward. This is the check
        /// PasskeyController.VerifySigningIntent's own doc comment says still had to be added
        /// here before the step-up gate was more than client-side theater; see also
        /// PasskeyService.RunStepUpSigningAsync's CAVEAT note on the client side, now closed.
        ///
        /// On success the intent is marked Consumed (SigningIntentStatus's own doc comment
        /// anticipates this one-time PendingAuth -> Verified -> Consumed lifecycle), so the same
        /// biometric approval can never be replayed to authorize a second signature.</summary>
        private async Task<(bool Allowed, string? Error)> EnforceStepUpIfEnrolledAsync(
            Custom_IdentityUser currentUser, Guid? intentId, string toBeSign, CancellationToken ct = default)
        {
            bool hasPasskey = await _context.WebAuthnCredentials.AnyAsync(c => c.UserId == currentUser.Id, ct);
            if (!hasPasskey)
            {
                return (true, null);
            }

            if (intentId == null)
            {
                return (false, "此帳號已註冊 Passkey/Face ID，簽章前必須先完成身分驗證（缺少 IntentId）。");
            }

            SigningIntent? intent = await _context.SigningIntents
                .FirstOrDefaultAsync(i => i.IntentId == intentId.Value, ct);
            if (intent == null || intent.UserId != currentUser.Id)
            {
                return (false, "找不到對應的簽章驗證請求。");
            }
            if (intent.Status != SigningIntentStatus.Verified)
            {
                return (false, "此簽章驗證請求尚未完成身分驗證或已被使用，請重新完成 Face ID/Touch ID 驗證。");
            }
            if (intent.ExpiresAt < DateTimeOffset.UtcNow)
            {
                intent.Status = SigningIntentStatus.Expired;
                await _context.SaveChangesAsync(ct);
                return (false, "簽章驗證請求已逾期，請重新完成 Face ID/Touch ID 驗證。");
            }

            byte[] actualHash = SHA256.HashData(Encoding.UTF8.GetBytes(toBeSign ?? ""));
            if (!actualHash.AsSpan().SequenceEqual(intent.DocumentHash))
            {
                return (false, "待簽章內容與身分驗證時核對的內容不一致，請重新完成 Face ID/Touch ID 驗證。");
            }

            intent.Status = SigningIntentStatus.Consumed;
            await _context.SaveChangesAsync(ct);
            return (true, null);
        }
        #endregion
    }    //EndLine

}
