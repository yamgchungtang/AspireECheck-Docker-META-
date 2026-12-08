using NIECheckCommon.Common;

namespace NIECheckCommon.Models
{
    // EC01-EC08（V4 規格「共用資料檔」）各筆明細的 DB/EF 持久化版本。
    //
    // 為什麼不是直接在 Ec01BankDetail...Ec08MemberDetail（NIECheckCommon.Common 命名空間，見
    // EcCommonDataModels.cs）上加 Id：EcCommonDataGenerators.cs 呼叫
    // FixedWidthSerializerByteAware.Serialize() 的每一處都沒有傳入 propertyOrder，該方法在沒有
    // propertyOrder 時會用反射掃描「傳入物件實際型別」的所有 public 屬性，依宣告順序
    // （MetadataToken）逐欄輸出——這正是產生送交票交所/參加銀行的 EC01-EC08 正式批次檔的途徑。
    // 若直接在那 8 個類別上加 Id 等 EF 專用欄位，會多出一欄規格書沒有定義的欄位到正式批次檔裡。
    //
    // 解法：這裡的 8 個 *DB 類別分別繼承對應的 Ec0XDetail，只加 Id（EF Core 慣例會自動當主鍵）；
    // EcCommonDataGenerators 永遠是 new Ec01BankDetail {...} 建立基底類別的執行個體，從未建立過
    // 這裡的衍生類別，反射序列化的輸出完全不受影響。與既有的
    // NIECheckCommon.Models.ECheckModelsG.MapEx.EndorsementHistory : ECheck.Models.API02.EndorsementHistory
    // （見 CheckDBMapEx.cs）是同一種「DTO 留給序列化／API，DB 關注點放在衍生類別」的慣例。
    //
    // 自然鍵的唯一索引在各專案（NIECheck／NIBankECheck）自己的 Identity_DbContext.OnModelCreating
    // 設定，這裡只放欄位本身。

    /// <summary> EC01（參加銀行總行代碼檔 bgbk.txt）明細的 DB 版本。自然鍵：BankCode。 </summary>
    public class Ec01BankDetailDB : Ec01BankDetail
    {
        public long Id { get; set; }
    }

    /// <summary> EC02（參加銀行分行代碼檔 bkbr.txt）明細的 DB 版本。自然鍵：BranchCode。 </summary>
    public class Ec02BranchDetailDB : Ec02BranchDetail
    {
        public long Id { get; set; }
    }

    /// <summary> EC03（手續費代碼檔 feecode.txt）明細的 DB 版本。自然鍵：FeeCode。 </summary>
    public class Ec03FeeCodeDetailDB : Ec03FeeCodeDetail
    {
        public long Id { get; set; }
    }

    /// <summary> EC04（交易回應代碼檔 txnerrorcode.txt）明細的 DB 版本。自然鍵：(TxCategoryCode, StatusCode, TxErrorCode)。 </summary>
    public class Ec04ErrorCodeDetailDB : Ec04ErrorCodeDetail
    {
        public long Id { get; set; }
    }

    /// <summary> EC05（一般本行支票申購用途代碼檔 purposecode.txt）明細的 DB 版本。自然鍵：PurposeCode。 </summary>
    public class Ec05PurposeCodeDetailDB : Ec05PurposeCodeDetail
    {
        public long Id { get; set; }
    }

    /// <summary> EC06（交換區碼檔 exchcode.txt）明細的 DB 版本。自然鍵：ExchangeZoneCode。 </summary>
    public class Ec06ExchangeZoneDetailDB : Ec06ExchangeZoneDetail
    {
        public long Id { get; set; }
    }

    /// <summary> EC07（縣市代碼檔 citycode.txt）明細的 DB 版本。自然鍵：CityCode。 </summary>
    public class Ec07CityCodeDetailDB : Ec07CityCodeDetail
    {
        public long Id { get; set; }
    }

    /// <summary> EC08（次平台業者代碼檔 member.txt）明細的 DB 版本。自然鍵：MemberCode。 </summary>
    public class Ec08MemberDetailDB : Ec08MemberDetail
    {
        public long Id { get; set; }
    }
}
