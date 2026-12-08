namespace NIAdminV1Client.Models;

/// <summary>
/// Mirrors NIBankECheck.OutputModels.ComboboxData - the shape returned by GET /api/Account/GetRoles
/// (value=role name, text=role description from the "RoleDescription" dictionary) and by
/// POST /api/Account/GetRoleClaims (value=text="ClaimType : ClaimValue" for each claim on the role).
/// </summary>
public class ComboboxDataDto
{
    public string value { get; set; } = "";
    public string text { get; set; } = "";
    public bool selected { get; set; }
}

/// <summary>
/// Mirrors NIBankECheck.InputModels.InputUserDt, trimmed to the fields the role-management actions on
/// AccountController actually read: roles (a single role name, or a ';'/','/' '-separated list for
/// Add/DeleteRole) and, for the claim actions (AddRoleClaim/RemoveRoleClaim/GetRoleClaims), type/value
/// for a single claim.
/// </summary>
public class RoleClaimRequest
{
    public string roles { get; set; } = "";
    public string type { get; set; } = "";
    public string value { get; set; } = "";
    public string claims { get; set; } = "";
}
