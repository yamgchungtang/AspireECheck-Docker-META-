namespace ApiTestClientBlazor.Models
{
    /// <summary>
    /// Mirrors NIGateV3._1.Identity.Models.TokenModel - the body for POST api/Login/RefreshToken against
    /// NIBankECheck. Same shape as ApiTestClient (WPF)'s own NIBankECheckTokenModel.
    /// </summary>
    public class NIBankECheckTokenModel
    {
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
    }

    /// <summary>
    /// Mirrors NIGateV3._1.OutputModels.RefreshResult_Model - the response shape for NIBankECheck's
    /// POST api/Login/RefreshToken. (LoginEx's own response has the same shape but isn't used here - this
    /// page sources its initial token pair from NIAdminV1's NIDictionary rather than logging in directly;
    /// see NIBankECheckQueryService.)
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

    /// <summary>
    /// Mirrors the {errorCode, message} JSON body NIBankECheck's JwtBearerEvents.OnChallenge writes on
    /// every 401 from an [Authorize] action (see NIBankECheck/Program.cs's OnChallenge handler):
    /// "TOKEN_EXPIRED" means the access token specifically expired (worth a RefreshToken call), anything
    /// else ("TOKEN_INVALID", or no body at all from an older server) means refreshing won't help - only a
    /// fresh login would. Same pattern NIAdminV1Pane.xaml.cs's CallNIBankECheckWithAutoRefreshAsync reacts
    /// to in the WPF app.
    /// </summary>
    public class NIBankECheckAuthChallengeResult
    {
        public string errorCode { get; set; } = "";
        public string message { get; set; } = "";
    }

    /// <summary>
    /// Mirrors NIBankECheck's EnsureCheckAccountInfoResult record (CheckAccountInfoDBsController.
    /// EnsureCheckAccountInfoDB): Account is the existing or newly-created CheckAccountInfoDB row
    /// (NIECheckCommon.Models.CheckAccountInfoDB, reused directly via this project's existing
    /// NIECheckCommon ProjectReference rather than duplicating its fields here), Created is true only
    /// when this call just inserted a new row (it was missing beforehand).
    /// </summary>
    public class EnsureCheckAccountInfoResult
    {
        public NIECheckCommon.Models.CheckAccountInfoDB? Account { get; set; }
        public bool Created { get; set; }
    }
}
