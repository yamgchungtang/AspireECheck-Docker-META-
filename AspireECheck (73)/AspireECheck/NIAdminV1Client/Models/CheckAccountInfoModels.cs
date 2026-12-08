namespace NIAdminV1Client.Models;

/// <summary>
/// Mirrors NIECheckCommon.Models.CheckAccountInfoDB (NIECheckCommon\Models\XChangeDBModels.cs), which itself
/// inherits CheckAccountInfo/CheckAccountInfo0 (NIECheckCommon\Models\ExchangeModels.cs). The fields below are
/// flattened from that inheritance chain into one client-side POCO, matching
/// CheckAccountInfoDBsController's (NIBankECheck) actual wire shape for GET/POST/PUT/DELETE and QueryCheckLocal.
/// </summary>
public class CheckAccountInfoDB
{
    public long Id { get; set; }

    /// <summary>提示行代號。</summary>
    public string payeeBkCod { get; set; } = "9990001";

    /// <summary>付款行代號，格式為 2 碼交換區碼 + 3 碼銀行代碼 + 4 碼分行代碼。</summary>
    public string? payingBkCod { get; set; }

    /// <summary>發票人帳號(支存帳號) - 9 碼，必要。</summary>
    public string drwrAcctNo { get; set; } = string.Empty;

    /// <summary>SQL Server rowversion（樂觀鎖用的並行權杖）- 不直接編輯，只是原樣往返：從查詢結果載入編輯表單時
    /// 保留下來，儲存（PutCheckAccountInfoDB）時原封不動送回。</summary>
    public byte[]? RowRevision { get; set; }

    /// <summary>支票號碼前綴。</summary>
    public string checkNoPrefix { get; set; } = "EK";

    /// <summary>下一個支票號碼。</summary>
    public string checkNoNow { get; set; } = string.Empty;

    /// <summary>剩餘支票數。</summary>
    public int availCheckCount { get; set; }

    /// <summary>決策規則。</summary>
    public string decisionRule { get; set; } = string.Empty;

    /// <summary>伺服器端自行管理（PostCheckAccountInfoDB/PutCheckAccountInfoDB 都會覆寫為
    /// DateTimeOffset.Now，不論送出什麼值）- 僅於查詢結果表格中顯示，編輯表單不提供輸入欄位。</summary>
    public DateTimeOffset? AlterDateTime { get; set; }

    // --- 繼承自 CheckAccountInfo0 ---

    /// <summary>付款地(付款銀行所在地) - 5 碼，必要。</summary>
    public string payingPlace { get; set; } = string.Empty;

    /// <summary>付款行名稱 - 必要。</summary>
    public string payingBkName { get; set; } = string.Empty;

    /// <summary>付款行電話 - 必要。</summary>
    public string payingBkTel { get; set; } = string.Empty;

    /// <summary>票據樣式："C" 中文樣式、"E" 英文樣式，預設 "C"。</summary>
    public string chTmplt { get; set; } = "C";

    /// <summary>發票人資訊：公司名稱/戶名 - 必要。</summary>
    public string drwr { get; set; } = string.Empty;

    /// <summary>發票地(支存戶登記地址) - 5 碼，必要。</summary>
    public string drwrPlace { get; set; } = string.Empty;
}

/// <summary>
/// Mirrors NIECheckCommon.Models.CheckAccountInfoQuery (NIECheckCommon\Models\ExchangeModels.cs) - the body
/// for POST api/CheckAccountInfoDBs/QueryCheckLocal (CheckAccountInfoDBsController.cs). Every field is
/// optional server-side; only non-empty ones are applied as filters.
/// </summary>
public class CheckAccountInfoQuery
{
    public string? payingPlace { get; set; }
    public string? payingBkName { get; set; }
    public string? payingBkTel { get; set; }
    public string? chTmplt { get; set; } = "C";
    public string? drwr { get; set; }
    public string? drwrPlace { get; set; }
    public string? payeeBkCod { get; set; }
    public string? payingBkCod { get; set; }
    public string? drwrAcctNo { get; set; }
    public string? checkNoPrefix { get; set; } = "EK";
    public string? checkNoNow { get; set; }
    public int? availCheckCount { get; set; }
    public DateTimeOffset? AlterDateTimeBegin { get; set; }
    public DateTimeOffset? AlterDateTimeEnd { get; set; }
}
