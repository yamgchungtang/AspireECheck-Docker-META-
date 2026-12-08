namespace NIAdminV1Client.Models;

/// <summary>
/// Mirrors NIBankECheck.InputModels.InputLoginDt - the body for POST /api/Login/LoginEx. Uid is optional
/// (LoginController only reads UserName/Password from it for LoginEx); left blank here since this client
/// has no meaningful machine/session id to send.
/// </summary>
public class NIBankECheckLoginRequest
{
    public string Uid { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
}

/// <summary>Mirrors NIGateV3._1.Identity.Models.TokenModel - the body for POST /api/Login/RefreshToken.</summary>
public class NIBankECheckTokenModel
{
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
}

/// <summary>
/// Mirrors NIGateV3._1.OutputModels.RefreshResult_Model - the response shape for both
/// POST /api/Login/LoginEx and POST /api/Login/RefreshToken.
/// </summary>
public class NIBankECheckLoginResult
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
    public string token { get; set; } = "";
    public string refreshToken { get; set; } = "";
    public DateTimeOffset expiration { get; set; }
    public string expirationString { get; set; } = "";
}

/// <summary>Mirrors NIAdminV1.OutputModels.Result_Model - the response shape for the NIAdminV1 server's own
/// GET /api/NIDictionaries/HSET (a Redis-backed key/value cache; used to persist the NIBankECheck token pair
/// on the NIAdminV1 server itself, mirroring BlazorAdminV3's DictionaryService.UpdateTokenCacheNIBankECheckAsync).</summary>
public class NIDictionaryResult
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
}

/// <summary>
/// Mirrors the JSON body NIBankECheck's (and NIAdminV1's/NIECheck's) JwtBearerEvents.OnChallenge now writes
/// on every 401 from an [Authorize]-protected action: errorCode "TOKEN_EXPIRED" means the access token
/// specifically expired (refreshing via RefreshToken is worth trying), errorCode "TOKEN_INVALID" means
/// anything else (missing token, bad signature, wrong audience) - refreshing a token that was never valid to
/// begin with won't help, only a fresh LoginEx will. Same {errorCode, message} envelope shape as
/// NIBankECheckLoginResult/NIDictionaryResult, but named separately since it represents a different kind of
/// response (an authentication challenge, not a business-logic result).
/// </summary>
public class NIBankECheckAuthChallengeResult
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
}
