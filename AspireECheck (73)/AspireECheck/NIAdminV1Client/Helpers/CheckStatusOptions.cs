using System.Collections.Generic;

namespace NIAdminV1Client.Helpers;

/// <summary>
/// One known "checkStatus" literal value together with a short English gloss, for populating the
/// InQueryCheckStatusBox / OutQueryCheckStatusBox pickers on NIBankECheckPane. checkStatus itself is a
/// plain free-text string column (see NIECheck/NIBankECheck IssueController.cs, InGoingController.cs,
/// OutGoingController.cs, CheckStatusMonitorService.cs) - this list covers the standalone literal values
/// actually assigned in those files. It deliberately excludes the composite prefix/suffix patterns (e.g.
/// "{existing}等待確認", "融資註記_{existing}", "{existing}.撤銷付款") since those are built from a base
/// status at runtime rather than being fixed strings of their own - the combo box stays editable
/// (IsEditable="True") so a composite value, or anything else not in this list, can still be typed and
/// filtered on exactly like the old plain TextBox allowed.
/// </summary>
public sealed record CheckStatusOption(string Value, string Meaning)
{
    public override string ToString() => Value;
}

public static class CheckStatusOptions
{
    public static readonly IReadOnlyList<CheckStatusOption> All = new List<CheckStatusOption>
    {
        new("簽發失敗", "Issue failed"),
        new("簽發中", "Issuing (in progress)"),
        new("簽發存入託收", "Issued, deposited for collection (confirmed)"),
        new("簽發存入託收等待確認", "Issued, deposited for collection, pending confirmation"),
        new("背書轉讓失敗", "Endorsement transfer failed"),
        new("背書轉讓存入託收", "Endorsement transfer, deposited for collection (confirmed)"),
        new("背書轉讓存入託收失敗", "Endorsement transfer deposit-for-collection failed"),
        new("背書轉讓存入託收等待確認", "Endorsement transfer deposited, pending confirmation"),
        new("改存中", "Re-deposit in progress"),
        new("改存失敗", "Re-deposit failed"),
        new("改存存入託收", "Re-deposit, deposited for collection (confirmed)"),
        new("改存存入託收失敗", "Re-deposit deposit-for-collection failed"),
        new("改存存入託收等待確認", "Re-deposit deposited, pending confirmation"),
        new("改存存入失敗", "Re-deposit deposit failed"),
        new("其他失敗情況", "Other failure"),
        new("資料庫保存失敗", "DB save failed"),
        new("贖回", "Redeemed"),
        new("作廢", "Voided"),
        new("提示交換", "Presented for clearing/exchange"),
        new("申請作業失敗", "Generic \"operation failed\" default seeded before switch logic runs"),
        new("本所代為操作退回", "Clearing house acted on behalf: returned/rejected"),
        new("本所代為操作作廢", "Clearing house acted on behalf: voided"),
        new("本所代為操作重行提示", "Clearing house acted on behalf: re-presented"),
        new("本所代為操作取消融資註記委託", "Clearing house acted on behalf: cancel financing-note"),
        new("本所代為操作假處分退票", "Clearing house acted on behalf: provisional-injunction dishonor"),
        new("本所代為操作撤銷假處分委託", "Clearing house acted on behalf: cancel provisional-injunction"),
    };
}
