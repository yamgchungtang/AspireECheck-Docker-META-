using System.Text.Json.Serialization;

namespace NIAdminV1Client.Models;

/// <summary>
/// Mirrors NIGateV3._1.InputModels.InputLoginDt (shared by NIBankECheck and NIECheck) and
/// NIAdminV1.InputModels.InputLoginDt, which have the identical shape: Uid, UserName, Password.
/// Uid must be sent as "" rather than omitted/null - the server does `login.Uid?.Split(":")` and then
/// indexes items[0] unconditionally, which throws a NullReferenceException if Uid is null.
/// </summary>
public class LoginRequest
{
    public string Uid { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
}

/// <summary>
/// Mirrors NIGateV3._1.OutputModels.LoginResult_Model (: Result_Model : OLD_Result_Model).
/// errorCode meanings per LoginController's Login() doc remarks:
/// 0 登入成功, 1 需要雙重密碼, 2 帳號已被鎖住, 3 密碼錯誤, 4 帳號錯誤, 5 重複登入,
/// 6 沒有使用帳號的日期太久了, 7 無效的日期時間字符串, 8/9 系統內部錯誤, 10 保護檢查失敗(SpecialLogin only).
/// </summary>
public class LoginResponse
{
    public string errorCode { get; set; } = "";
    public string message { get; set; } = "";
    public string token { get; set; } = "";
}

/// <summary>One target service the WPF client can talk to.</summary>
public class ApiTarget
{
    public string Name { get; set; } = "";
    public string BaseUrl { get; set; } = "";

    public override string ToString() => $"{Name}  ({BaseUrl})";
}
