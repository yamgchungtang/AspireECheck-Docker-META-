using NIECheckCommon.Models;
using System.Collections.Frozen;

namespace NIECheckCommon.Common;

/// <summary>
/// CheckInfoDB 屬性層級授權用的 Claim 常數與合法可寫屬性清單。
/// </summary>
public static class CheckInfoDBClaims
{
    /// <summary>
    /// Claim 型別：FEEL unary-test，input 為屬性名稱，定義允許寫入的屬性子集。
    /// 範例值: "checkstatus, comment, txType3_1"
    /// </summary>
    public const string Write = "CheckInfoDB-Write";

    /// <summary>
    /// Claim 型別：FEEL unary-test，input 為屬性名稱，定義允許讀取的屬性子集。
    /// 若使用者無此 Claim，預設允許讀取全部。
    /// 範例值: "not(discntBkCod, discntAcctNo)"
    /// </summary>
    public const string Read = "CheckInfoDB-Read";

    /// <summary>
    /// Claim 型別：格式為 "{屬性名稱}:{FEEL值限制式}"，限制可寫入的具體值。
    /// 範例值: "checkstatus:\"03\",\"04\""
    /// </summary>
    public const string WriteConstraint = "CheckInfoDB-WriteConstraint";

    /// <summary>
    /// CheckInfoDB 中允許透過授權機制控管寫入的屬性集合。
    /// (排除 Id、RowRevision、listXxx 等系統/集合屬性)
    /// </summary>
    public static readonly FrozenSet<string> WritableProperties = new HashSet<string>
    {
        // CheckInfoDB 直接屬性
        nameof(CheckInfoDB.checkstatus),
        nameof(CheckInfoDB.checkstatus3),
        nameof(CheckInfoDB.paidstatus),
        nameof(CheckInfoDB.txType1_1),
        nameof(CheckInfoDB.txType3_1),
        nameof(CheckInfoDB.txType4_1),
        nameof(CheckInfoDB.comment),
        nameof(CheckInfoDB.prsnClrgD),
        nameof(CheckInfoDB.discntBkCod),
        nameof(CheckInfoDB.discntAcctNo),
        nameof(CheckInfoDB.discntID),
        nameof(CheckInfoDB.IssueDate),
        // CheckInfoBase 繼承的可異動屬性
        nameof(CheckInfoDB.amt),
        nameof(CheckInfoDB.checkD),
        nameof(CheckInfoDB.payeeOnly),
        nameof(CheckInfoDB.trnsfDate),
        nameof(CheckInfoDB.endorser),
        nameof(CheckInfoDB.endorsID),
    }.ToFrozenSet();
}