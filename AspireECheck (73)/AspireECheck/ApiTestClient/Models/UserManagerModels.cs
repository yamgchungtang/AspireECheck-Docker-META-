namespace ApiTestClient.Models;

/// <summary>
/// Mirrors NIAdminV1.InputModels.InputUserDt as returned inside UserGridData.rows by
/// GET /api/Account/GetAllUsers. GetAllUsers() only ever populates uid/uname/UserName/branch/roles/claims
/// for this call (upass/type/value are always "" here - they're used by other AccountController actions
/// that reuse the same DTO, e.g. AddUser/EditUserPass).
/// </summary>
public class UserRow
{
    public string uid { get; set; } = "";
    public string upass { get; set; } = "";
    public string uname { get; set; } = "";
    public string UserName { get; set; } = "";
    /// <summary>Space/comma/semicolon-separated role names (see InputUserDt.roles doc comment).</summary>
    public string roles { get; set; } = "";
    /// <summary>Semicolon-separated "key value" claim pairs (see InputUserDt.claims doc comment).</summary>
    public string claims { get; set; } = "";
    public string branch { get; set; } = "";
    public string type { get; set; } = "";
    public string value { get; set; } = "";
}

/// <summary>Mirrors NIAdminV1.OutputModels.UserGridData (: EasyUi_Model).</summary>
public class UserGridResponse
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
    public int total { get; set; }
    public List<UserRow> rows { get; set; } = new();
}

/// <summary>
/// Mirrors NIAdminV1.InputModels.UserQueryData for POST /api/Account/QueryUsers. Only "branch" (the
/// company code) is used by this client - AccountController.QueryUsers treats it as StartsWith on the
/// user's Companycode (or EndsWith too if bBranchExact is set); every other field defaults to "" which
/// QueryUsers treats as "don't filter on this".
/// </summary>
public class UserQueryRequest
{
    public string uid { get; set; } = "";
    public string uname { get; set; } = "";
    public string UserName { get; set; } = "";
    public bool bUserNameExact { get; set; }
    public string roles { get; set; } = "";
    public bool bRoleAny { get; set; } = true;
    public string claims { get; set; } = "";
    public bool bClaimAny { get; set; } = true;
    public string branch { get; set; } = "";
    public bool bBranchExact { get; set; }
    public string udateBegin { get; set; } = "";
    public string udateEnd { get; set; } = "";
    public string ubuild { get; set; } = "";
}

/// <summary>
/// Minimal body for POST /api/Account/UpdateUser2 (query params RoleStr/ClaimStr carry the new roles/
/// claims separately - see AuthenticatedApiClient call site). The server binds this into a full
/// NIAdminV1.Identity.Custom_IdentityUser, but its reflection-based update loop only actually copies
/// Uname and Companycode from it onto the existing record; UserName is just the lookup key, and Uid is
/// only reused when re-adding roles/claims (mirrors AddUser's convention of Uid == UserName). Every other
/// Custom_IdentityUser/IdentityUser field is irrelevant here and left at its default.
/// </summary>
public class UpdateUserRequest
{
    public string UserName { get; set; } = "";
    public string Uid { get; set; } = "";
    public string Uname { get; set; } = "";
    public string Companycode { get; set; } = "";
}

/// <summary>Mirrors NIAdminV1.OutputModels.Result_Model - the response shape for AddUser/UpdateUser2/DeleteUser.</summary>
public class ApiResultResponse
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
}
