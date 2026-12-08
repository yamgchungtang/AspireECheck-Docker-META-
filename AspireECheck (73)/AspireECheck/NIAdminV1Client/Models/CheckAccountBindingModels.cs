namespace NIAdminV1Client.Models;

/// <summary>
/// 單一已綁定的支票帳戶，鏡射 NIAdminV1 AccountController 的 CheckAccountBinding 回應形狀（GET
/// api/Account/GetCheckAccountBindings，[Authorize] - 用目前登入使用者的 NIAdminV1 Bearer Token，
/// 不經過 NIBankECheckClient）。IsDefault 表示這是否為使用者目前的預設/使用中帳戶。payingBkCod 為
/// null/空值代表該筆不可作為付款(發票人)帳戶使用；payeeBkCod 為 null/空值代表該筆不可作為提示(執票人)
/// 帳戶使用 - 兩者至少會有一個有值（與 ApiTestClientBlazor 的 InGoingQuery.razor/CustodialSigningService
/// 用的同一組資料一致）。
/// </summary>
public class CheckAccountBinding
{
    public string? payingBkCod { get; set; }
    public string drwrAcctNo { get; set; } = "";
    public string? drwr { get; set; }
    public string? drwrPlace { get; set; }
    public bool isDefault { get; set; }
    public string? payeeBkCod { get; set; }
}
