namespace NIAdminV1Client.Models;

/// <summary>
/// Mirrors NIECheckCommon.Models.AliasDB (NIECheckCommon\Models\BankDBModels.cs). Only ever seen here as a
/// read-only nested entry inside BankInfoDB.listAliasDB (via GetBankInfoDB/GetBankInfoByCode/QueryBankInfo,
/// all of which .Include(e => e.listAliasDB)) - this panel doesn't edit aliases directly.
/// </summary>
public class AliasDB
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public long BankInfoDBId { get; set; }
}

/// <summary>
/// Mirrors NIECheckCommon.Models.BankInfoDB, the entity CRUD'd by NIECheck's BankInfoDBsController
/// (api/BankInfoDBs/*). Same shape is used for both NIECheck's and NIBankECheck's BankInfoDBsController -
/// the two controllers are near-identical copies sharing this model.
/// </summary>
public class BankInfoDB
{
    public long Id { get; set; }

    /// <summary>銀行代號，7 碼 like 0170089.</summary>
    public string Code { get; set; } = "";

    /// <summary>銀行名稱 like 台灣銀行埔里分行.</summary>
    public string Name { get; set; } = "";

    public string? MobileIP { get; set; }
    public string? WebIP { get; set; }
    public string? OtherIP { get; set; }

    public DateTimeOffset? CloseBegin { get; set; }
    public DateTimeOffset? CloseEnd { get; set; }

    /// <summary>銀行所在地代碼（戶役政縣市代碼，5 碼）。</summary>
    public string? bankPlace { get; set; }
    public string? bankTel { get; set; }

    public List<AliasDB>? listAliasDB { get; set; }
}

/// <summary>
/// Mirrors NIECheckCommon.Models.BankInfoQuery for POST api/BankInfoDBs/QueryBankInfo
/// (BankInfoDBsController.cs). Every field is optional - null/empty means "don't filter on this". Only
/// Code/Name are exposed as filter-bar inputs here; the rest default away.
/// </summary>
public class BankInfoQuery
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? MobileIP { get; set; }
    public string? WebIP { get; set; }
    public string? OtherIP { get; set; }
    public DateTimeOffset? CloseBegin { get; set; }
    public DateTimeOffset? CloseEnd { get; set; }
    public DateTimeOffset? DateTimeCheck { get; set; }
    public string? bankPlace { get; set; }
    public string? bankTel { get; set; }
}
