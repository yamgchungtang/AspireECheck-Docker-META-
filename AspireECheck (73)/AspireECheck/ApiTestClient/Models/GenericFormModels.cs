namespace ApiTestClient.Models;

/// <summary>
/// Mirrors NIECheckCommon.Models.GenericFormCode - the entity actually used by NIBankECheck's
/// GenericFormCodesController (route /api/GenericFormCodes/[action]; the controller has
/// "using NIECheckCommon.Models;" - a *different*, unused GenericFormCode class also exists in
/// NIBankECheck.Models.BCPData.cs but is not the one the controller/DbContext binds to).
/// Notably RowRevision ([Timestamp] byte[]?, for optimistic concurrency) only exists on the
/// NIECheckCommon version - the NIBankECheck.Models one is missing it entirely, which would make
/// PutGenericForm's `Entry(existing).Property(e => e.RowRevision)` fail to compile against that
/// other class. Property names below match the server's exact casing, including the lowercase-first
/// "listGenericFormProperties"/"listGenericFormApproveLogs" collection names (not PascalCase).
/// </summary>
public class GenericFormCodeDto
{
    public long Id { get; set; }
    public string? FormCode { get; set; }
    public string FormName { get; set; } = "";
    /// <summary>PDF bytes. System.Text.Json serializes byte[] as a base64 string automatically -
    /// no manual encoding needed on either send or receive.</summary>
    public byte[]? FormFileContent { get; set; }
    public string? FormFileName { get; set; }
    /// <summary>Free-text status. Values observed in BlazorNICheck's FormCode.razor: 暫存草稿 (draft),
    /// 案件待審核 (pending review), 案件已審核 (approved), 案件已退件 (rejected), 案件已結案 (finished).</summary>
    public string Status { get; set; } = "暫存草稿";
    public string? AgentCode { get; set; }
    /// <summary>Approver routing string. BlazorNICheck's FormCode.razor builds this client-side by
    /// concatenating a PM-approver multi-select and a Manager-approver multi-select into one
    /// comma-separated string - there is no separate ApprovePM/ApproveMA field on the server entity.
    /// This client exposes it as a single editable comma-separated text field instead of two multi-selects.</summary>
    public string? ApprovePath { get; set; } = "";
    public DateTimeOffset? CreateDateTime { get; set; }
    public string? CreateUserID { get; set; }
    public DateTimeOffset? RevisionDateTime { get; set; }
    public string? RevisionUserID { get; set; }
    public long Revision { get; set; }
    public List<GenericFormPropertyDto>? listGenericFormProperties { get; set; } = new();
    public List<GenericFormApproveLogDto>? listGenericFormApproveLogs { get; set; } = new();
    /// <summary>Required on PutGenericForm for optimistic-concurrency checking - always round-trip
    /// the value most recently read from the server (GetGenericForm/GetGenericForms), never a cached
    /// older one, or the server returns 409 Conflict.</summary>
    public byte[]? RowRevision { get; set; }
}

/// <summary>Mirrors NIECheckCommon.Models.GenericFormProperty (a form's dynamic Tag/Value attributes).</summary>
public class GenericFormPropertyDto
{
    /// <summary>0 (or omitted) = insert; an existing Id = update; an existing row's Id left out of the
    /// list sent to PutGenericForm = delete (server-side CollectionSyncHelper semantics).</summary>
    public long Id { get; set; }
    public long GenericFormCodeId { get; set; }
    public string Tag { get; set; } = "";
    public string Value { get; set; } = "";
    public DateTimeOffset? CreateDateTime { get; set; }
    public string? CreateUserID { get; set; }
    public DateTimeOffset? ModifyDateTime { get; set; }
    public string? ModifyUserID { get; set; }
}

/// <summary>Mirrors NIECheckCommon.Models.GenericFormApproveLog (one approval-step history entry).</summary>
public class GenericFormApproveLogDto
{
    public long Id { get; set; }
    public long GenericFormCodeId { get; set; }
    public string ApproveStep { get; set; } = "";
    public string ApproverCode { get; set; } = "";
    public string? ApproverName { get; set; }
    public string Status { get; set; } = "";
    public string? ApproveContent { get; set; }
    public DateTimeOffset ApproveDateTime { get; set; }
}
