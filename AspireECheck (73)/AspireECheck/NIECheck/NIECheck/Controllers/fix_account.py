import io

path = "AccountController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

sig_edits = [
    ("        public async Task<UserGridData> GetUsersOnRole([FromBody] UserSearchData userSearchData)\r\n",
     "        public async Task<UserGridData> GetUsersOnRole([FromBody] UserSearchData userSearchData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<UserGridData> QueryUsers([FromBody] UserQueryData userQueryData)\r\n",
     "        public async Task<UserGridData> QueryUsers([FromBody] UserQueryData userQueryData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> UpdateUser(Custom_IdentityUser user)\r\n",
     "        public async Task<Result_Model> UpdateUser(Custom_IdentityUser user, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> UpdateUser2(string? RoleStr, string? ClaimStr, Custom_IdentityUser user_new) //20250117_David\r\n",
     "        public async Task<Result_Model> UpdateUser2(string? RoleStr, string? ClaimStr, Custom_IdentityUser user_new, CancellationToken ct = default) //20250117_David\r\n", 1),
    ("        public async Task<string> UpdateUserPending(Custom_IdentityUser user)\r\n",
     "        public async Task<string> UpdateUserPending(Custom_IdentityUser user, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> DiscardUpdateUserPending(string strPendingResult)\r\n",
     "        public async Task<Result_Model> DiscardUpdateUserPending(string strPendingResult, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> ApproveUpdateUserPending(string strPendingResult)\r\n",
     "        public async Task<Result_Model> ApproveUpdateUserPending(string strPendingResult, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<StringList_Result_Model> GetUpdatePendingUser(DateTimeRange dtRange)\r\n",
     "        public async Task<StringList_Result_Model> GetUpdatePendingUser(DateTimeRange dtRange, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<UserGridData> GetAllUsers()\r\n",
     "        public async Task<UserGridData> GetAllUsers(CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddUser([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> AddUser([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddUser2([FromBody] InputUserDt userData) //20250117_David\r\n",
     "        public async Task<Result_Model> AddUser2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David\r\n", 1),
    ("        public async Task<string> ActionPending([FromBody] InputUserDt userData, long nMode)\r\n",
     "        public async Task<string> ActionPending([FromBody] InputUserDt userData, long nMode, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> ApproveActionPending([FromBody] string strPendingResult, long nMode)\r\n",
     "        public async Task<Result_Model> ApproveActionPending([FromBody] string strPendingResult, long nMode, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<StringList_Result_Model> GetActionPending(DateTimeRange dtRange, long nMode)\r\n",
     "        public async Task<StringList_Result_Model> GetActionPending(DateTimeRange dtRange, long nMode, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> DiscardActionPending([FromBody] string strPendingResult, long nMode)\r\n",
     "        public async Task<Result_Model> DiscardActionPending([FromBody] string strPendingResult, long nMode, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<UserDataDetail> GetUserData([FromBody] InputUserDt userData)\r\n",
     "        public async Task<UserDataDetail> GetUserData([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> DeleteUser([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> DeleteUser([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> EditUserPass([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> EditUserPass([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<List<string>> GetUserRoles([FromBody] InputUserDt userData)\r\n",
     "        public async Task<List<string>> GetUserRoles([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<List<ComboboxData>> GetDetailedUserRoles([FromBody] InputUserDt userData)\r\n",
     "        public async Task<List<ComboboxData>> GetDetailedUserRoles([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddRole([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> AddRole([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddUserRole([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> AddUserRole([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddUserRole2([FromBody] InputUserDt userData) //20250117_David\r\n",
     "        public async Task<Result_Model> AddUserRole2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David\r\n", 1),
    ("        public async Task<Result_Model> DeleteRole([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> DeleteRole([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> RemoveUserRole([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> RemoveUserRole([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<List<ComboboxData>> GetRoleClaims([FromBody] InputUserDt userData)\r\n",
     "        public async Task<List<ComboboxData>> GetRoleClaims([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<List<ComboboxData>> GetUserClaims([FromBody] InputUserDt userData)\r\n",
     "        public async Task<List<ComboboxData>> GetUserClaims([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddRoleClaim([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> AddRoleClaim([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddUserClaim([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> AddUserClaim([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> AddUserClaim2([FromBody] InputUserDt userData) //20250117_David\r\n",
     "        public async Task<Result_Model> AddUserClaim2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David\r\n", 1),
    ("        public async Task<Result_Model> RemoveRoleClaim([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> RemoveRoleClaim([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> RemoveUserClaim([FromBody] InputUserDt userData)\r\n",
     "        public async Task<Result_Model> RemoveUserClaim([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        private async Task<bool> SectionPermit(string section = \"AddRoles\", string roleToAdd = \"\")\r\n",
     "        private async Task<bool> SectionPermit(string section = \"AddRoles\", string roleToAdd = \"\", CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> EnableLockoutAccounts([FromBody] UserQueryData userQueryData, string? EndDatetime, string? format = null)\r\n",
     "        public async Task<Result_Model> EnableLockoutAccounts([FromBody] UserQueryData userQueryData, string? EndDatetime, string? format = null, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> DisableLockoutAccounts([FromBody] UserQueryData userQueryData)\r\n",
     "        public async Task<Result_Model> DisableLockoutAccounts([FromBody] UserQueryData userQueryData, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> IsInAnyRole(string? userName, [FromBody] List<string> roleNames)\r\n",
     "        public async Task<Result_Model> IsInAnyRole(string? userName, [FromBody] List<string> roleNames, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> IsInAllRole(string? userName, [FromBody] List<string> roleNames)\r\n",
     "        public async Task<Result_Model> IsInAllRole(string? userName, [FromBody] List<string> roleNames, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> HasClaimAny([FromBody] List<OneClaim> claims)\r\n",
     "        public async Task<Result_Model> HasClaimAny([FromBody] List<OneClaim> claims, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> HasClaimAll([FromBody] List<OneClaim> claims)\r\n",
     "        public async Task<Result_Model> HasClaimAll([FromBody] List<OneClaim> claims, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> UserHasClaim(string? username, string type, string value)\r\n",
     "        public async Task<Result_Model> UserHasClaim(string? username, string type, string value, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<string> GetUserClaim(string? username, string type)\r\n",
     "        public async Task<string> GetUserClaim(string? username, string type, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> UserHasClaimAny(string? username, [FromBody] List<OneClaim> claims)\r\n",
     "        public async Task<Result_Model> UserHasClaimAny(string? username, [FromBody] List<OneClaim> claims, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<Result_Model> UserHasClaimAll(string? username, [FromBody] List<OneClaim> claims)\r\n",
     "        public async Task<Result_Model> UserHasClaimAll(string? username, [FromBody] List<OneClaim> claims, CancellationToken ct = default)\r\n", 1),
    ("        private async Task<Result_Model> _AddUserRole([FromBody] InputUserDt userData)\r\n",
     "        private async Task<Result_Model> _AddUserRole([FromBody] InputUserDt userData, CancellationToken ct = default)\r\n", 1),
    ("        private async Task<Result_Model> _AddUserRole2([FromBody] InputUserDt userData) //20250117_David\r\n",
     "        private async Task<Result_Model> _AddUserRole2([FromBody] InputUserDt userData, CancellationToken ct = default) //20250117_David\r\n", 1),
]

# order matters: resolve the ambiguous-indentation pair FIRST so the shorter-indent
# single occurrence left afterward is unambiguous.
selfcall_edits_ordered = [
    ("                        bool permit = await SectionPermit(\"AddRoles\", role);\r\n",
     "                        bool permit = await SectionPermit(\"AddRoles\", role, ct);\r\n", 2),
    ("                    bool permit = await SectionPermit(\"AddRoles\", role);\r\n",
     "                    bool permit = await SectionPermit(\"AddRoles\", role, ct);\r\n", 1),

    ("                UserDataDetail d = await GetUserData(userData1);\r\n",
     "                UserDataDetail d = await GetUserData(userData1, ct);\r\n", 2),
    ("                    UserDataDetail d = await GetUserData(userData);\r\n",
     "                    UserDataDetail d = await GetUserData(userData, ct);\r\n", 1),

    ("                await DisableLockoutAccounts(userQueryData);\r\n",
     "                await DisableLockoutAccounts(userQueryData, ct);\r\n", 2),

    ("                            var rm = await AddUserClaim(userData);\r\n",
     "                            var rm = await AddUserClaim(userData, ct);\r\n", 2),
    ("                            var r = await AddUserClaim(uD);\r\n",
     "                            var r = await AddUserClaim(uD, ct);\r\n", 1),

    ("                var r = await UserHasClaim(username, claim.Type, claim.Value);\r\n",
     "                var r = await UserHasClaim(username, claim.Type, claim.Value, ct);\r\n", 2),

    ("                        rm = await IsInAnyRole(oneUser.UserName ?? \"\", roleArray.ToList());\r\n",
     "                        rm = await IsInAnyRole(oneUser.UserName ?? \"\", roleArray.ToList(), ct);\r\n", 1),
    ("                        var re = await IsInAnyRole(null, roleNames);\r\n",
     "                        var re = await IsInAnyRole(null, roleNames, ct);\r\n", 1),
    ("                        rm = await IsInAllRole(oneUser.UserName ?? \"\", roleArray.ToList());\r\n",
     "                        rm = await IsInAllRole(oneUser.UserName ?? \"\", roleArray.ToList(), ct);\r\n", 1),
    ("                        rm = await UserHasClaimAny(oneUser.UserName ?? \"\", lClaim);\r\n",
     "                        rm = await UserHasClaimAny(oneUser.UserName ?? \"\", lClaim, ct);\r\n", 1),
    ("                        rm = await UserHasClaimAll(oneUser.UserName ?? \"\", lClaim);\r\n",
     "                        rm = await UserHasClaimAll(oneUser.UserName ?? \"\", lClaim, ct);\r\n", 1),
    ("                            var r = await AddUserRole(uD);\r\n",
     "                            var r = await AddUserRole(uD, ct);\r\n", 1),
    ("                    var r = await AddUserRole2(uD); //20250117_David\r\n",
     "                    var r = await AddUserRole2(uD, ct); //20250117_David\r\n", 1),
    ("                    var r2 = await AddUserClaim2(uD2); //20250117_David\r\n",
     "                    var r2 = await AddUserClaim2(uD2, ct); //20250117_David\r\n", 1),
    ("                var rm = await EnableLockoutAccounts(userQueryData, \"30230312123000 + 08:00\", null);\r\n",
     "                var rm = await EnableLockoutAccounts(userQueryData, \"30230312123000 + 08:00\", null, ct);\r\n", 1),
    ("            var result = await UpdateUser(user);\r\n",
     "            var result = await UpdateUser(user, ct);\r\n", 1),
    ("                            var addRolesResult = await _AddUserRole(userData);\r\n",
     "                            var addRolesResult = await _AddUserRole(userData, ct);\r\n", 1),
    ("                            var addRolesResult = await _AddUserRole2(userData); //20250117_David\r\n",
     "                            var addRolesResult = await _AddUserRole2(userData, ct); //20250117_David\r\n", 1),
    ("            var result = await AddUser(inputuser);\r\n",
     "            var result = await AddUser(inputuser, ct);\r\n", 1),
    ("                        bool permit = await SectionPermit(\"DeleteRoles\", roleOne);\r\n",
     "                        bool permit = await SectionPermit(\"DeleteRoles\", roleOne, ct);\r\n", 1),
    ("                            bool permit = await SectionPermit(\"DeleteRoles\", r);\r\n",
     "                            bool permit = await SectionPermit(\"DeleteRoles\", r, ct);\r\n", 1),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in sig_edits:
    actual = text.count(old)
    assert actual == expect, f"[sig] expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

for old, new, expect in selfcall_edits_ordered:
    actual = text.count(old)
    assert actual == expect, f"[self] expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new, expect)

if "using System.Threading;" not in text:
    import re
    m = re.search(r'^using System.Security.Permissions;\r\n', text, re.M)
    text = text[:m.end()] + "using System.Threading;\r\n" + text[m.end():]

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK AccountController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
