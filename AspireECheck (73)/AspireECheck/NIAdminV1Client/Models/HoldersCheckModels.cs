namespace NIAdminV1Client.Models;

/// <summary>
/// Mirrors ECheck.Models.API08.UserUnsignedData (NIECheckCommon\Models\ECheckModelsG\API8.cs) - the raw
/// request body for POST api/OutGoing/SendEnquery (OutGoingController.cs, "API 8.0 帳號戶名查詢"). The
/// controller action takes this type directly as [FromBody] (not wrapped in Request&lt;T&gt;/TransData
/// itself - SendMessageWrapperAsync builds that envelope internally), so this is everything the client
/// needs to send.
/// </summary>
public class HoldersCheckUserUnsignedData
{
    /// <summary>提示行代號 - 7 碼數字。</summary>
    public string payeeBkCod { get; set; } = string.Empty;

    /// <summary>執票人帳號 - 16 碼數字。</summary>
    public string payeeAcctInfo { get; set; } = string.Empty;

    /// <summary>執票人身分識別代碼 - 2 碼，規格上允許 "01"~"06"（已知：01 統編、02 手機號碼、03 戶名、04 統編末4碼；
    /// 05/06 用途未在本程式庫其他地方標註，此表單不代為猜測，僅依規格允許輸入）。</summary>
    public string payeeNo { get; set; } = string.Empty;

    /// <summary>執票人身份資訊 - 依 payeeNo 選擇的識別方式而定的實際內容，長度 4~1078 碼。</summary>
    public string payeeIdNo { get; set; } = string.Empty;
}
