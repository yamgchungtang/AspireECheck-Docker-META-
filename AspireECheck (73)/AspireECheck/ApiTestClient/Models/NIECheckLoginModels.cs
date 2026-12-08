namespace ApiTestClient.Models;

/// <summary>
/// Mirrors TelerikBlazorApp1.InputLoginDt (BlazorAdminV3's Common/swaggerClient.cs) - the body for
/// POST /api/Administration/LoginEx, NIECheck's own login action (a different route than NIBankECheck's
/// /api/Login/LoginEx - confirmed against LoginCenter.razor, which calls NIECheck via
/// "{baseUrl}/api/Administration/LoginEx"). Uid is optional, left blank for the same reason as
/// NIBankECheckLoginRequest.Uid.
/// </summary>
public class NIECheckLoginRequest
{
    public string Uid { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
}

/// <summary>Mirrors NIECheckCommon's TokenModel - the body for POST /api/Login/RefreshToken on NIECheck
/// (NIECheck has its own independent LoginController.RefreshToken, a separate token domain from
/// NIBankECheck's, even though the route path happens to match).</summary>
public class NIECheckTokenModel
{
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
}

/// <summary>
/// Mirrors TelerikBlazorApp1.RefreshResult_Model - the response shape for both
/// POST /api/Administration/LoginEx and POST /api/Login/RefreshToken on NIECheck. Same field shape as
/// NIBankECheckLoginResult (both ultimately trace back to the same {errorCode, message, token, refreshToken,
/// expiration, expirationString} convention used across this codebase family), kept as a separate type since
/// it represents a distinct token domain - accidentally mixing an NIECheck token into NIBankECheck's cache
/// (or vice versa) is exactly the kind of copy-paste bug this session already found and fixed once in
/// BlazorAdminV3's CheckQueryIssueService.RefreshToken().
/// </summary>
public class NIECheckLoginResult
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
    public string token { get; set; } = "";
    public string refreshToken { get; set; } = "";
    public DateTimeOffset expiration { get; set; }
    public string expirationString { get; set; } = "";
}

/// <summary>Same {errorCode, message} envelope as NIBankECheckAuthChallengeResult - NIECheck's own
/// JwtBearerEvents.OnChallenge writes the same shape on a 401 (TOKEN_EXPIRED vs TOKEN_INVALID).</summary>
public class NIECheckAuthChallengeResult
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
}
