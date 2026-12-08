namespace ApiTestClient.Models;

// Query-filter request DTOs for the EC01-EC08 ("共用資料檔") CRUD/查詢 panels added to NIECheckPane -
// one per Ec0X...DetailsController's own Ec0X...QueryFilter class (NIECheck.Controllers, api/Ec0X.../Query).
// The row/edit type itself (NIECheckCommon.Models.Ec0X...DetailDB) is used directly from NIECheckCommon
// (already project-referenced for BouncyCastlePkcs7Signer - see ApiTestClient.csproj), fully qualified at
// each use site rather than a blanket "using NIECheckCommon.Models;" - that namespace also declares its own
// BankInfoDB, which would collide with ApiTestClient.Models.BankInfoDB (BankInfoModels.cs) if both were in
// scope unqualified. Only these request-filter DTOs need redeclaring client-side, since the NIECheck web API
// project itself (where Ec0X...QueryFilter actually lives) isn't referenced by this WPF project.

/// <summary>Client-side mirror of NIECheck.Controllers.Ec01BankDetailDBQueryFilter (NIECheck's own
/// Ec01...DetailsController.cs) for POST api/Ec01BankDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec01BankDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec01QueryFilter
{
    public long? BankCode { get; set; }
    public string? BankName { get; set; }
    public long? ActivateDate { get; set; }
    public long? DeactivateDate { get; set; }
}


/// <summary>Client-side mirror of NIECheck.Controllers.Ec02BranchDetailDBQueryFilter (NIECheck's own
/// Ec02...DetailsController.cs) for POST api/Ec02BranchDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec02BranchDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec02QueryFilter
{
    public long? BranchCode { get; set; }
    public long? HeadBankCode { get; set; }
    public string? BranchShortName { get; set; }
    public long? ActivateDate { get; set; }
    public long? DeactivateDate { get; set; }
    public long? ExchangeZoneCode { get; set; }
    public long? CityCode { get; set; }
    public string? SyncWithHeadBank { get; set; }
}


/// <summary>Client-side mirror of NIECheck.Controllers.Ec03FeeCodeDetailDBQueryFilter (NIECheck's own
/// Ec03...DetailsController.cs) for POST api/Ec03FeeCodeDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec03FeeCodeDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec03QueryFilter
{
    public long? FeeCode { get; set; }
    public string? ItemName { get; set; }
    public long? ActivateDate { get; set; }
    public string? Remark { get; set; }
}


/// <summary>Client-side mirror of NIECheck.Controllers.Ec04ErrorCodeDetailDBQueryFilter (NIECheck's own
/// Ec04...DetailsController.cs) for POST api/Ec04ErrorCodeDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec04ErrorCodeDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec04QueryFilter
{
    public string? TxCategoryCode { get; set; }
    public string? StatusCode { get; set; }
    public string? TxErrorCode { get; set; }
    public string? Description { get; set; }
}


/// <summary>Client-side mirror of NIECheck.Controllers.Ec05PurposeCodeDetailDBQueryFilter (NIECheck's own
/// Ec05...DetailsController.cs) for POST api/Ec05PurposeCodeDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec05PurposeCodeDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec05QueryFilter
{
    public string? PurposeCode { get; set; }
    public string? PurposeName { get; set; }
}


/// <summary>Client-side mirror of NIECheck.Controllers.Ec06ExchangeZoneDetailDBQueryFilter (NIECheck's own
/// Ec06...DetailsController.cs) for POST api/Ec06ExchangeZoneDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec06ExchangeZoneDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec06QueryFilter
{
    // CHANGE (2026-10-29): long? -> string?, mirroring NIECheckCommon.Common.Ec06ExchangeZoneDetail.
    // ExchangeZoneCode's own type change and NIECheck.Controllers.Ec06ExchangeZoneDetailDBQueryFilter's
    // matching change (the server-side type this class mirrors).
    public string? ExchangeZoneCode { get; set; }
    public string? ExchangeZoneName { get; set; }
}


/// <summary>Client-side mirror of NIECheck.Controllers.Ec07CityCodeDetailDBQueryFilter (NIECheck's own
/// Ec07...DetailsController.cs) for POST api/Ec07CityCodeDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec07CityCodeDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec07QueryFilter
{
    public long? CityCode { get; set; }
    public string? CityName { get; set; }
}


/// <summary>Client-side mirror of NIECheck.Controllers.Ec08MemberDetailDBQueryFilter (NIECheck's own
/// Ec08...DetailsController.cs) for POST api/Ec08MemberDetails/Query - ApiTestClient references
/// NIECheckCommon (for NIECheckCommon.Models.Ec08MemberDetailDB itself) but not the NIECheck web API project, so the
/// request DTO is redeclared here rather than shared, same as BankInfoQuery mirrors
/// NIECheckCommon.Models.BankInfoQuery in BankInfoModels.cs. Every field is optional - null
/// means "don't filter on this".</summary>
public class Ec08QueryFilter
{
    public long? MemberCode { get; set; }
    public string? MemberName { get; set; }
    public string? MemberTaxId { get; set; }
    public long? ActivateDate { get; set; }
    public long? DeactivateDate { get; set; }
}
