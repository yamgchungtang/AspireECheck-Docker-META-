using System.ComponentModel.DataAnnotations;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// V4 規格「共用資料檔」EC01-EC08 的明細錄模型。欄位順序即為輸出順序（<see cref="FixedWidthSerializerByteAware"/>
    /// 以宣告順序／MetadataToken 決定序列化順序，與既有 FixedWidthSerializer 的慣例相同），[StringLength(N)]
    /// 的 N 一律是「byte 寬度」而不是字元數，對應 V4 規格書 P.241-249 逐欄位抄錄。
    /// </summary>
    /// <remarks>
    /// 數字欄位一律宣告為 <c>long</c>／<c>long?</c>（而非 string），讓 <see cref="FixedWidthSerializerByteAware"/>
    /// 依 CLR 型別自動判定「數字欄位，右靠左補 0」；為 null 時序列化為全 0，對應規格「資料為 0 或空值時，
    /// 該筆記錄仍須列出」。文數字欄位宣告為 string，序列化時以 byte 長度右靠左補空白／截斷。
    /// </remarks>
    public class Ec01BankDetail
    {
        /// <summary> 參加銀行代號（7 碼數字）。 </summary>
        [Display(Name = "參加銀行代號")]
        [StringLength(7)]
        public long BankCode { get; set; }

        /// <summary> 參加銀行名稱。 </summary>
        [Display(Name = "參加銀行名稱")]
        [StringLength(80)]
        public string BankName { get; set; } = "";

        /// <summary> 啟用日期 yyyyMMdd（西元）。 </summary>
        [Display(Name = "啟用日期")]
        [StringLength(8)]
        public long? ActivateDate { get; set; }

        /// <summary> 停用日期 yyyyMMdd（西元）；尚未停用時留 null，序列化為全 0。 </summary>
        [Display(Name = "停用日期")]
        [StringLength(8)]
        public long? DeactivateDate { get; set; }
    }

    public class Ec02BranchDetail
    {
        /// <summary> 分行代號（7 碼數字）。 </summary>
        [Display(Name = "分行代號")]
        [StringLength(7)]
        public long BranchCode { get; set; }

        /// <summary> 總行代號（7 碼數字）。 </summary>
        [Display(Name = "總行代號")]
        [StringLength(7)]
        public long HeadBankCode { get; set; }

        /// <summary> 分行簡稱。 </summary>
        [Display(Name = "分行簡稱")]
        [StringLength(40)]
        public string BranchShortName { get; set; } = "";

        /// <summary> 啟用日期 yyyyMMdd（西元）。 </summary>
        [Display(Name = "啟用日期")]
        [StringLength(8)]
        public long? ActivateDate { get; set; }

        /// <summary> 停用日期 yyyyMMdd（西元）。 </summary>
        [Display(Name = "停用日期")]
        [StringLength(8)]
        public long? DeactivateDate { get; set; }

        /// <summary> 交換所代號（2 碼，交換區碼）。 </summary>
        [Display(Name = "交換所代號")]
        [StringLength(2)]
        public long ExchangeZoneCode { get; set; }

        /// <summary> 縣市代碼（5 碼）。 </summary>
        [Display(Name = "縣市代碼")]
        [StringLength(5)]
        public long CityCode { get; set; }

        /// <summary> 與總行設定同步：Y/N，預設 "Y"。 </summary>
        [Display(Name = "與總行同步")]
        [StringLength(1)]
        public string SyncWithHeadBank { get; set; } = "Y";
    }

    public class Ec03FeeCodeDetail
    {
        /// <summary> 手續費代號（3 碼數字）。 </summary>
        [Display(Name = "手續費代號")]
        [StringLength(3)]
        public long FeeCode { get; set; }

        /// <summary> 交易項目名稱。 </summary>
        [Display(Name = "交易項目名稱")]
        [StringLength(40)]
        public string ItemName { get; set; } = "";

        /// <summary> 發動行手續費正負號：+/-。 </summary>
        [Display(Name = "發動行手續費正負號")]
        [StringLength(1)]
        public string IssuerFeeSign { get; set; } = "+";

        /// <summary> 發動行手續費（含角分，8 碼數字）。 </summary>
        [Display(Name = "發動行手續費")]
        [StringLength(8)]
        public long IssuerFee { get; set; }

        /// <summary> （折扣後）發動行手續費正負號：+/-。 </summary>
        [Display(Name = "折扣後發動行手續費正負號")]
        [StringLength(1)]
        public string DiscountIssuerFeeSign { get; set; } = "+";

        /// <summary> （折扣後）發動行手續費（含角分）。 </summary>
        [Display(Name = "折扣後發動行手續費")]
        [StringLength(8)]
        public long DiscountIssuerFee { get; set; }

        /// <summary> 接收行手續費正負號：+/-。 </summary>
        [Display(Name = "接收行手續費正負號")]
        [StringLength(1)]
        public string ReceiverFeeSign { get; set; } = "+";

        /// <summary> 接收行手續費（含角分）。 </summary>
        [Display(Name = "接收行手續費")]
        [StringLength(8)]
        public long ReceiverFee { get; set; }

        /// <summary> （折扣後）接收行手續費正負號：+/-。 </summary>
        [Display(Name = "折扣後接收行手續費正負號")]
        [StringLength(1)]
        public string DiscountReceiverFeeSign { get; set; } = "+";

        /// <summary> （折扣後）接收行手續費（含角分）。 </summary>
        [Display(Name = "折扣後接收行手續費")]
        [StringLength(8)]
        public long DiscountReceiverFee { get; set; }

        /// <summary> 交換所手續費正負號：+/-。 </summary>
        [Display(Name = "交換所手續費正負號")]
        [StringLength(1)]
        public string ClearingFeeSign { get; set; } = "+";

        /// <summary> 交換所手續費（含角分）。 </summary>
        [Display(Name = "交換所手續費")]
        [StringLength(8)]
        public long ClearingFee { get; set; }

        /// <summary> （折扣後）交換所手續費正負號：+/-。 </summary>
        [Display(Name = "折扣後交換所手續費正負號")]
        [StringLength(1)]
        public string DiscountClearingFeeSign { get; set; } = "+";

        /// <summary> （折扣後）交換所手續費（含角分）。 </summary>
        [Display(Name = "折扣後交換所手續費")]
        [StringLength(8)]
        public long DiscountClearingFee { get; set; }

        /// <summary> 啟用日期 yyyyMMdd（西元）。 </summary>
        [Display(Name = "啟用日期")]
        [StringLength(8)]
        public long? ActivateDate { get; set; }

        /// <summary> 備註。 </summary>
        [Display(Name = "備註")]
        [StringLength(100)]
        public string Remark { get; set; } = "";
    }

    public class Ec04ErrorCodeDetail
    {
        /// <summary> 交易類別代碼（4 碼，文數字）：見 <see cref="EcMessageCodeEntry.TxCategoryCode"/>。 </summary>
        [Display(Name = "交易類別代碼")]
        [StringLength(4)]
        public string TxCategoryCode { get; set; } = "";

        /// <summary> 狀態碼：E=error、I=info。 </summary>
        [Display(Name = "狀態碼")]
        [StringLength(1)]
        public string StatusCode { get; set; } = "";

        /// <summary> 交易回應代碼（4 碼）。 </summary>
        [Display(Name = "交易回應代碼")]
        [StringLength(4)]
        public string TxErrorCode { get; set; } = "";

        /// <summary> 交易狀況說明。 </summary>
        [Display(Name = "交易狀況說明")]
        [StringLength(100)]
        public string Description { get; set; } = "";
    }

    public class Ec05PurposeCodeDetail
    {
        /// <summary> 申購用途代碼（3 碼）。 </summary>
        [Display(Name = "申購用途代碼")]
        [StringLength(3)]
        public string PurposeCode { get; set; } = "";

        /// <summary> 申購用途名稱。 </summary>
        [Display(Name = "申購用途名稱")]
        [StringLength(60)]
        public string PurposeName { get; set; } = "";
    }

    public class Ec06ExchangeZoneDetail
    {
        // CHANGE (2026-10-29): ExchangeZoneCode changed from long to string on request. [StringLength]
        // on a numeric field is this file's own documented convention (see the class-level <remarks>
        // above: long/long? fields serialize as zero-padded numerics via FixedWidthSerializerByteAware's
        // CLR-type-based dispatch), so the previous long ExchangeZoneCode already round-tripped
        // correctly for the fixed-width EC06 file output (e.g. 1 -> "01"). The type change therefore
        // flips FixedWidthSerializerByteAware onto its STRING code path instead (space-padded/truncated
        // by byte length, not zero-padded) - the value assigned here must already be exactly 2 digits,
        // zero-padded, with no sign or whitespace. [RegularExpression] below enforces that shape at the
        // model-validation layer (ASP.NET Core [ApiController] auto-validation on API-bound requests
        // only - it does NOT run for a plain in-process `new Ec06ExchangeZoneDetail { ... }` followed by
        // FixedWidthSerializerByteAware.Serialize(), so EcCommonDataGenerators.BuildEc06's own call site
        // was updated separately to format with "D2" so it keeps producing a valid 2-digit value).
        /// <summary> 交換區碼（2 碼數字）。 </summary>
        [Display(Name = "交換區碼")]
        [StringLength(2)]
        [RegularExpression(@"^\d{2}$", ErrorMessage = "{0}必須為 2 碼數字")]
        public string ExchangeZoneCode { get; set; } = "";

        /// <summary> 交換區（名稱說明）。 </summary>
        [Display(Name = "交換區名稱")]
        [StringLength(40)]
        public string ExchangeZoneName { get; set; } = "";
    }

    public class Ec07CityCodeDetail
    {
        /// <summary> 縣市代碼（5 碼數字）。 </summary>
        [Display(Name = "縣市代碼")]
        [StringLength(5)]
        public long CityCode { get; set; }

        /// <summary> 縣市名稱。 </summary>
        [Display(Name = "縣市名稱")]
        [StringLength(40)]
        public string CityName { get; set; } = "";
    }

    public class Ec08MemberDetail
    {
        /// <summary> 次平台業者代碼（7 碼數字）。 </summary>
        [Display(Name = "次平台業者代碼")]
        [StringLength(7)]
        public long MemberCode { get; set; }

        /// <summary> 次平台業者名稱。 </summary>
        [Display(Name = "次平台業者名稱")]
        [StringLength(100)]
        public string MemberName { get; set; } = "";

        /// <summary> 次平台業者統編。 </summary>
        [Display(Name = "次平台業者統編")]
        [StringLength(10)]
        public string MemberTaxId { get; set; } = "";

        /// <summary> 啟用日期 yyyyMMdd（西元）。 </summary>
        [Display(Name = "啟用日期")]
        [StringLength(8)]
        public long? ActivateDate { get; set; }

        /// <summary> 停用日期 yyyyMMdd（西元）。 </summary>
        [Display(Name = "停用日期")]
        [StringLength(8)]
        public long? DeactivateDate { get; set; }
    }
}
