using ApiTestClientBlazor.Common;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// Converted from ApiTestClient (WPF)'s NIAdminV1Pane "使用者管理" section
    /// (SearchAsync / AddUserAsync / UpdateUserAsync / DeleteButton_Click in NIAdminV1Pane.xaml.cs).
    ///
    /// The WPF app hand-rolled its own request/response DTOs (UserQueryRequest, UserRow,
    /// UpdateUserRequest, UserGridResponse, ApiResultResponse) and called NIAdminV1's Account endpoints
    /// with a raw HttpClient + System.Text.Json. This version instead reuses the NSwag-generated
    /// swagger1Client (see OpenAPIs/swagger1.json / obj/swagger1Client.cs, generated on build) and its
    /// matching strongly-typed methods, which BlazorAdminV3's Login.razor already uses successfully
    /// against the same NIAdminV1 backend:
    ///   QueryUsersAsync(UserQueryData) -&gt; UserGridData
    ///   AddUserAsync(InputUserDt)      -&gt; Result_Model
    ///   UpdateUser2Async(roleStr, claimStr, Custom_IdentityUser) -&gt; Result_Model
    ///   DeleteUserAsync(InputUserDt)   -&gt; Result_Model
    ///
    /// Field mapping notes (verified against the generated types):
    ///   - UserQueryData.Branch/BBranchExact replaces the WPF UserQueryRequest.branch filter
    ///     (BBranchExact=false reproduces the WPF StartsWith-on-branch semantics).
    ///   - InputUserDt{UserName,Upass,Uname,Branch,Roles,Claims} is a direct match for the WPF UserRow
    ///     shape used by AddUser/DeleteUser.
    ///   - UpdateUser2Async's body is Custom_IdentityUser (ASP.NET Identity's user model: Id, UserName,
    ///     etc.), NOT the WPF's lean UpdateUserRequest{UserName,Uid,Uname,Companycode}. Custom_IdentityUser
    ///     has no Uname/Companycode slot, so those two values (sent by the WPF app on every update) are
    ///     simply dropped here. The actual role/claim change rides entirely on the roleStr/claimStr query
    ///     parameters, exactly as in the WPF app, so no functional behaviour is expected to change - but
    ///     this is worth re-checking against the real backend once it can be exercised.
    /// </summary>
    public class UserManagementService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<UserManagementService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;

        public UserManagementService(
            HttpClient httpClient,
            ILogger<UserManagementService> logger,
            ProtectedSessionStorageHelper helper)
        {
            _httpClient = httpClient;
            _logger = logger;
            _helper = helper;
        }

        private async Task<swagger1Client> CreateClientAsync()
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);
            return new swagger1Client(new MySetting().ApiUrl, _httpClient);
        }

        /// <summary>Converted from WPF SearchAsync(): POST api/Account/QueryUsers.</summary>
        public async Task<UserGridData> QueryUsersAsync(string branchFilter)
        {
            var client = await CreateClientAsync();
            var request = new UserQueryData
            {
                Branch = branchFilter ?? string.Empty,
                BBranchExact = false,
            };

            try
            {
                return await client.QueryUsersAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "QueryUsersAsync failed");
                return new UserGridData { ErrorCode = "-1", Message = ex.Message, Rows = new List<InputUserDt>(), Total = 0 };
            }
        }

        /// <summary>
        /// 以角色名稱查詢目前具有該角色的所有使用者。POST api/Account/GetUsersOnRole（伺服器端標記
        /// [AllowAnonymous]，不需要此處 CreateClientAsync 所設的 Authorization 標頭 - 調用時仍照設，因為
        /// 這是共用的用戶端建立邏輯，沒有特別為這個端點另外省略）。主要供
        /// NavMenu.razor 判斷「使用者管理」選單項是否要隱藏（只給具備 "uu" 角色的使用者使用）。
        /// </summary>
        /// <param name="role">角色名稱（例如 "uu"）。</param>
        /// <returns>具有該角色的使用者列表；查詢失敗時 Rows 為空列表（此時 ErrorCode
        /// 會是 "-1"），讓呼叫端可以用「清單為空」來保守地假設沒有該角色。</returns>
        public async Task<UserGridData> GetUsersOnRoleAsync(string role)
        {
            var client = await CreateClientAsync();
            var request = new UserSearchData { Role = role };

            try
            {
                return await client.GetUsersOnRoleAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetUsersOnRoleAsync({Role}) failed", role);
                return new UserGridData { ErrorCode = "-1", Message = ex.Message, Rows = new List<InputUserDt>(), Total = 0 };
            }
        }

        /// <summary>Converted from WPF AddUserAsync(): POST api/Account/AddUser.</summary>
        public async Task<Result_Model> AddUserAsync(InputUserDt user)
        {
            var client = await CreateClientAsync();
            try
            {
                return await client.AddUserAsync(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AddUserAsync failed");
                return new Result_Model { ErrorCode = "-1", Message = ex.Message };
            }
        }

        /// <summary>
        /// Converted from WPF UpdateUserAsync(): POST api/Account/UpdateUser2?RoleStr=...&amp;ClaimStr=...
        /// See the class remarks above re: the Uname/Companycode fields the WPF body no longer carries.
        /// </summary>
        public async Task<Result_Model> UpdateUser2Async(string userName, string roleStr, string claimStr)
        {
            var client = await CreateClientAsync();
            var body = new Custom_IdentityUser
            {
                Id = userName,
                UserName = userName,
                // Uid is the one non-nullable property on Custom_IdentityUser (NIAdminV1's EF Identity
                // user entity - every other field is nullable) - ASP.NET Core's automatic model
                // validation therefore treats it as implicitly [Required], rejecting the request with
                // a 400 ("The Uid field is required.") if it's left unset/null, even though
                // AccountController.UpdateUser2 itself never actually reads user_new.Uid (it only
                // copies Uname/Companycode from the submitted body onto the existing user record).
                // UserName is reused here as a harmless non-empty placeholder, same as Id above.
                Uid = userName,
            };

            try
            {
                return await client.UpdateUser2Async(roleStr ?? string.Empty, claimStr ?? string.Empty, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UpdateUser2Async failed");
                return new Result_Model { ErrorCode = "-1", Message = ex.Message };
            }
        }

        /// <summary>Converted from WPF DeleteButton_Click(): POST api/Account/DeleteUser.</summary>
        public async Task<Result_Model> DeleteUserAsync(string userName)
        {
            var client = await CreateClientAsync();
            var body = new InputUserDt { UserName = userName };

            try
            {
                return await client.DeleteUserAsync(body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DeleteUserAsync failed");
                return new Result_Model { ErrorCode = "-1", Message = ex.Message };
            }
        }
    }
}
