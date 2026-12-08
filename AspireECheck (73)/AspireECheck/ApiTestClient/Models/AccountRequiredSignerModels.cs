namespace ApiTestClient.Models;

/// <summary>
/// Mirrors NIGateV3._1.SignModels.AccountRequiredSignerDto (NIBankECheck\SignModels\PendingIssuanceDTO.cs) -
/// one active roster row as returned by GET api/OutGoing/GetAccountRequiredSigners. Display is a
/// client-only helper (not part of the wire shape - this type is only ever deserialized from a
/// response, never serialized back as a request body, so an extra get-only property here is safe)
/// used by SignerRosterListBox's DisplayMemberPath in NIBankECheckPane.xaml.
/// </summary>
public class AccountRequiredSignerDto
{
    /// <summary>0-based signing order position. Provisional/editable client-side before Save - the
    /// server always recomputes the real Order from RequiredSigners' array position on
    /// SetAccountRequiredSigners, exactly like NIBankECheckPane.xaml.cs's RenumberSigners recomputes
    /// it from list position after every Add/Remove/Move here.</summary>
    public int Order { get; set; }

    /// <summary>簽署人 kid - 純業務識別字串，不與登入帳號建立外鍵關聯。</summary>
    public string Kid { get; set; } = string.Empty;

    /// <summary>角色 - 顯示用，例如 "分行經理"。</summary>
    public string? RoleLabel { get; set; }

    /// <summary>誰呼叫 SetAccountRequiredSigners 建立了這一列（稽核用途）。</summary>
    public string? UpdatedByKid { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string Display => $"{Order}. {Kid}" + (string.IsNullOrEmpty(RoleLabel) ? "" : $"（{RoleLabel}）");
}

/// <summary>
/// Mirrors NIGateV3._1.SignModels.RequiredSignerRequest - one signer slot sent as part of
/// SetAccountRequiredSignersRequest.RequiredSigners, in strict signing order.
/// </summary>
public class RequiredSignerRequest
{
    public string Kid { get; set; } = string.Empty;
    public string? RoleLabel { get; set; }
}

/// <summary>
/// Mirrors NIGateV3._1.SignModels.SetAccountRequiredSignersRequest - the body for POST
/// api/OutGoing/SetAccountRequiredSigners (OutGoingController.cs). Replaces the WHOLE active roster
/// for AccountId atomically in one call: existing active rows are deactivated (IsActive=false), not
/// edited in place, and RequiredSigners[i] becomes the new Order=i server-side.
///
/// AccountId is NOT drwrAcctNo alone - per AccountRequiredSignerDB's own doc comment
/// (NIECheckCommon\Models\ECheckModelsG\pending-issuance.cs) it's 分行代碼(payingBkCod)＋帳號
/// (drwrAcctNo) concatenated with no separator (e.g. "0040071" + drwrAcctNo). Nothing server-side
/// composes, validates, or enforces this convention - CreatePendingIssuance / GetAccountRequiredSigners
/// / SetAccountRequiredSigners all just take whatever AccountId string the caller sends - so
/// NIBankECheckPane.xaml's AccountRequiredSigners CRUD panel composes it from two boxes
/// (付款行代號／帳號) rather than exposing one free-text AccountId field, to avoid the silent-mismatch
/// risk: a typo'd or differently-formatted AccountId here would make GetAccountRequiredSigners return
/// an empty roster with no error, or SetAccountRequiredSigners silently create a roster
/// CreatePendingIssuance's own AccountId would never match.
/// </summary>
public class SetAccountRequiredSignersRequest
{
    public string AccountId { get; set; } = string.Empty;
    public List<RequiredSignerRequest> RequiredSigners { get; set; } = new();
    public string? UpdatedByKid { get; set; }
}
