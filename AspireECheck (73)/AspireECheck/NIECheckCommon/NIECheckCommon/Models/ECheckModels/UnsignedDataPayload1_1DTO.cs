using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NIECheckCommon.Models
{
    /// <summary>
    /// 背書歷程資訊 DTO (Endorsement Information DTO)
    /// </summary>
    /// <remarks>
    /// <para>用於記錄支票的背書轉讓歷程。</para>
    /// <para>當 txType="02"(背書轉讓) 或 txType="03"(託收) 時為必要。</para>
    /// <para>若為改存，無需將該筆記錄列入背書轉讓歷程。</para>
    /// </remarks>
    public class EndorsementDTO
    {
        /// <summary>
        /// 轉讓日期 (必要欄位，格式 yyyyMMdd)
        /// Transfer date (Required, format yyyyMMdd)
        /// </summary>
        /// <example>20260204</example>
        [Required(ErrorMessage = "轉讓日期為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "轉讓日期必須為 8 碼 (yyyyMMdd)")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "轉讓日期格式必須為 yyyyMMdd (8 位數字)")]
        [Display(Name = "轉讓日期")]
        public string TrnsfDate { get; set; } = string.Empty;

        /// <summary>
        /// 背書人資訊：公司名稱/戶名 (必要欄位，長度 1-160)
        /// Endorser information: Company name/Account name (Required, length 1-160)
        /// </summary>
        /// <example>測試公司股份有限公司</example>
        [Required(ErrorMessage = "背書人資訊為必要欄位")]
        [StringLength(160, MinimumLength = 1, ErrorMessage = "背書人資訊長度必須在 1-160 字元之間")]
        [Display(Name = "背書人資訊")]
        public string Endorser { get; set; } = string.Empty;

        /// <summary>
        /// 背書人銀行代號 (必要欄位，固定 7 碼)
        /// Endorser's bank code (Required, fixed 7 characters)
        /// </summary>
        /// <example>0010017</example>
        [Required(ErrorMessage = "背書人銀行代號為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "背書人銀行代號必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "背書人銀行代號格式必須為 7 位數字")]
        [Display(Name = "背書人銀行代號")]
        public string EndorseBank { get; set; } = string.Empty;

        /// <summary>
        /// 背書人之銀行往來帳號 (必要欄位，長度 1-16，右靠左補 0，需填滿 16 位)
        /// Endorser's bank account number (Required, length 1-16, right-aligned, left-padded with 0, must be 16 digits)
        /// </summary>
        /// <example>0000001234567890</example>
        [Required(ErrorMessage = "背書人帳號為必要欄位")]
        [StringLength(16, MinimumLength = 1, ErrorMessage = "背書人帳號長度必須在 1-16 字元之間")]
        [RegularExpression(@"^\d{1,16}$", ErrorMessage = "背書人帳號必須為數字")]
        [Display(Name = "背書人帳號")]
        public string EndorseAcct { get; set; } = string.Empty;

        /// <summary>
        /// 被背書人身份資訊 (必要欄位，長度 1-534)
        /// Endorsee identity information (Required, length 1-534)
        /// </summary>
        /// <remarks>
        /// <para><strong>依據身份識別代碼可以是：</strong></para>
        /// <list type="bullet">
        ///   <item><description><strong>企業戶：</strong>統一編號 (8 位數字)</description></item>
        ///   <item><description><strong>個人戶：</strong>手機號碼 / 戶名 / 統編後 4 碼 (三擇一)</description></item>
        /// </list>
        /// </remarks>
        /// <example>12345678</example>
        [Required(ErrorMessage = "被背書人身份資訊為必要欄位")]
        [StringLength(534, MinimumLength = 1, ErrorMessage = "被背書人身份資訊長度必須在 1-534 字元之間")]
        [Display(Name = "被背書人身份資訊")]
        public string EndrseIdNo { get; set; } = string.Empty;

        /// <summary>
        /// 被背書人銀行代號 (必要欄位，固定 7 碼)
        /// Endorsee's bank code (Required, fixed 7 characters)
        /// </summary>
        /// <example>0010017</example>
        [Required(ErrorMessage = "被背書人銀行代號為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "被背書人銀行代號必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "被背書人銀行代號格式必須為 7 位數字")]
        [Display(Name = "被背書人銀行代號")]
        public string EndrseeBkCod { get; set; } = string.Empty;

        /// <summary>
        /// 被背書人帳號 (必要欄位，固定 16 位，右靠左補 0)
        /// Endorsee's account number (Required, fixed 16 characters, right-aligned, left-padded with 0)
        /// </summary>
        /// <example>0000001234567890</example>
        [Required(ErrorMessage = "被背書人帳號為必要欄位")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "被背書人帳號必須為 16 碼")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "被背書人帳號格式必須為 16 位數字")]
        [Display(Name = "被背書人帳號")]
        public string EndrseeAcctInfo { get; set; } = string.Empty;
    }

    /// <summary>
    /// 電子支票票據資料 DTO (API 1.0 - 發支票)
    /// Electronic Check Data Transfer Object (API 1.0 - Issue Check)
    /// </summary>
    /// <remarks>
    /// <para>用於 API 1.0 發支票交易，包含完整的票據資訊與背書歷程。</para>
    /// <para><strong>付款地/發票地代碼對照：</strong></para>
    /// <list type="bullet">
    ///   <item>10002=宜蘭縣, 10004=新竹縣, 10005=苗栗縣</item>
    ///   <item>10007=彰化縣, 10008=南投縣, 10009=雲林縣</item>
    ///   <item>10010=嘉義縣, 10013=屏東縣, 10014=臺東縣</item>
    ///   <item>10015=花蓮縣, 10016=澎湖縣, 10017=基隆市</item>
    ///   <item>10018=新竹市, 10020=嘉義市, 09007=連江縣</item>
    ///   <item>09020=金門縣, 63000=臺北市, 64000=高雄市</item>
    ///   <item>65000=新北市, 66000=臺中市, 67000=臺南市, 68000=桃園市</item>
    /// </list>
    /// </remarks>
    public class UnsignedDataPayload1DTO
    {
        /// <summary>
        /// 是否禁止背書轉讓 (必要欄位，預設 false)
        /// Whether endorsement is prohibited (Required, default false)
        /// </summary>
        /// <remarks>
        /// <para>true = 禁止背書轉讓 (劃平行線)</para>
        /// <para>false = 允許背書轉讓</para>
        /// </remarks>
        [Required(ErrorMessage = "是否禁止背書轉讓為必要欄位")]
        [Display(Name = "禁止背書轉讓")]
        public bool PayeeOnly { get; set; } = false;

        /// <summary>
        /// 付款地 (必要欄位，固定 5 碼)
        /// Payment place (Required, fixed 5 characters)
        /// </summary>
        /// <remarks>
        /// 付款銀行所在地，參照戶役政資訊系統縣市資料代碼
        /// </remarks>
        /// <example>63000</example>
        [Required(ErrorMessage = "付款地為必要欄位")]
        [StringLength(5, MinimumLength = 5, ErrorMessage = "付款地必須為 5 碼")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "付款地格式必須為 5 位數字")]
        [Display(Name = "付款地")]
        public string PayingPlace { get; set; } = string.Empty;

        /// <summary>
        /// 付款行名稱 (必要欄位，長度 1-80)
        /// Paying bank name (Required, length 1-80)
        /// </summary>
        /// <example>臺灣銀行埔里分行</example>
        [Required(ErrorMessage = "付款行名稱為必要欄位")]
        [StringLength(80, MinimumLength = 1, ErrorMessage = "付款行名稱長度必須在 1-80 字元之間")]
        [Display(Name = "付款行名稱")]
        public string PayingBkName { get; set; } = string.Empty;

        /// <summary>
        /// 付款行電話 (必要欄位，長度 8-20，區碼與電話須以"-"隔開)
        /// Paying bank telephone (Required, length 8-20, area code and number separated by "-")
        /// </summary>
        /// <example>049-2991231</example>
        [Required(ErrorMessage = "付款行電話為必要欄位")]
        [StringLength(20, MinimumLength = 8, ErrorMessage = "付款行電話長度必須在 8-20 字元之間")]
        //[RegularExpression(@"^\d{2,4}-\d{6,8}$", ErrorMessage = "付款行電話格式必須為 區碼-電話號碼 (例如: 02-12345678)")]
        [Display(Name = "付款行電話")]
        public string PayingBkTel { get; set; } = string.Empty;

        /// <summary>
        /// 票據樣式 (必要欄位，固定 1 碼，預設 "C")
        /// Check template (Required, fixed 1 character, default "C")
        /// </summary>
        /// <remarks>
        /// <para>"C" = 中文樣式</para>
        /// <para>"E" = 英文樣式</para>
        /// </remarks>
        /// <example>C</example>
        [Required(ErrorMessage = "票據樣式為必要欄位")]
        [StringLength(1, MinimumLength = 1, ErrorMessage = "票據樣式必須為 1 碼")]
        [RegularExpression(@"^[CE]$", ErrorMessage = "票據樣式必須為 'C'(中文) 或 'E'(英文)")]
        [Display(Name = "票據樣式")]
        public string ChTmplt { get; set; } = "C";

        /// <summary>
        /// 發票人資訊：公司名稱/戶名 (必要欄位，長度 1-160)
        /// Drawer information: Company name/Account name (Required, length 1-160)
        /// </summary>
        /// <remarks>
        /// 付款人姓名或商號
        /// </remarks>
        /// <example>測試公司股份有限公司</example>
        [Required(ErrorMessage = "發票人資訊為必要欄位")]
        [StringLength(160, MinimumLength = 1, ErrorMessage = "發票人資訊長度必須在 1-160 字元之間")]
        [Display(Name = "發票人資訊")]
        public string Drwr { get; set; } = string.Empty;

        /// <summary>
        /// 發票地 (必要欄位，固定 5 碼)
        /// Drawer place (Required, fixed 5 characters)
        /// </summary>
        /// <remarks>
        /// 發票人於銀行登記之營業所、住所或居所，參照戶役政資訊系統縣市資料代碼
        /// </remarks>
        /// <example>63000</example>
        [Required(ErrorMessage = "發票地為必要欄位")]
        [StringLength(5, MinimumLength = 5, ErrorMessage = "發票地必須為 5 碼")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "發票地格式必須為 5 位數字")]
        [Display(Name = "發票地")]
        public string DrwrPlace { get; set; } = string.Empty;
    }

    /// <summary>
    /// 票據資料容器 DTO
    /// Check information container DTO
    /// </summary>
    public class CheckInfoContainerDTO
    {
        /// <summary>
        /// 票據資料 (必要)
        /// Check information (Required)
        /// </summary>
        [Required(ErrorMessage = "票據資料為必要欄位")]
        [Display(Name = "票據資料")]
        public UnsignedDataPayload1_1 CheckInfo { get; set; } = new();
    }

    /// <summary>
    /// 票據資料查詢條件 DTO
    /// Check information query criteria DTO
    /// </summary>
    public class CheckInfoQueryDTO
    {
        /// <summary>
        /// 發票人資訊 (部分比對)
        /// Drawer information (partial match)
        /// </summary>
        [StringLength(160)]
        [Display(Name = "發票人資訊")]
        public string? Drwr { get; set; }

        /// <summary>
        /// 付款行名稱 (部分比對)
        /// Paying bank name (partial match)
        /// </summary>
        [StringLength(80)]
        [Display(Name = "付款行名稱")]
        public string? PayingBkName { get; set; }

        /// <summary>
        /// 付款地代碼
        /// Payment place code
        /// </summary>
        [StringLength(5, MinimumLength = 5)]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "付款地格式必須為 5 位數字")]
        [Display(Name = "付款地")]
        public string? PayingPlace { get; set; }

        /// <summary>
        /// 發票地代碼
        /// Drawer place code
        /// </summary>
        [StringLength(5, MinimumLength = 5)]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "發票地格式必須為 5 位數字")]
        [Display(Name = "發票地")]
        public string? DrwrPlace { get; set; }

        /// <summary>
        /// 票據樣式 (C 或 E)
        /// Check template (C or E)
        /// </summary>
        [StringLength(1)]
        [RegularExpression(@"^[CE]$", ErrorMessage = "票據樣式必須為 'C' 或 'E'")]
        [Display(Name = "票據樣式")]
        public string? ChTmplt { get; set; }

        /// <summary>
        /// 是否禁止背書轉讓
        /// Whether endorsement is prohibited
        /// </summary>
        [Display(Name = "禁止背書轉讓")]
        public bool? PayeeOnly { get; set; }

        /// <summary>
        /// 是否包含背書記錄
        /// Whether to include endorsement records
        /// </summary>
        [Display(Name = "包含背書記錄")]
        public bool IncludeEndorsements { get; set; } = false;
    }

    /// <summary>
    /// 票據資料回應 DTO
    /// Check information response DTO
    /// </summary>
    public class CheckInfoResponseDTO
    {
        /// <summary>
        /// 操作是否成功
        /// Whether the operation succeeded
        /// </summary>
        [Display(Name = "成功")]
        public bool Success { get; set; }

        /// <summary>
        /// 回應代碼
        /// Response code
        /// </summary>
        [Display(Name = "回應代碼")]
        public string? Code { get; set; }

        /// <summary>
        /// 回應訊息
        /// Response message
        /// </summary>
        [Display(Name = "回應訊息")]
        public string? Message { get; set; }

        /// <summary>
        /// 票據資料
        /// Check information data
        /// </summary>
        [Display(Name = "票據資料")]
        public UnsignedDataPayload1_1? Data { get; set; }
    }

    /// <summary>
    /// 付款地/發票地代碼常數
    /// Payment/Drawer place code constants
    /// </summary>
    public static class PlaceCodeConstants
    {
        public const string YilanCounty = "10002";      // 宜蘭縣
        public const string HsinchuCounty = "10004";    // 新竹縣
        public const string MiaoliCounty = "10005";     // 苗栗縣
        public const string ChanghuaCounty = "10007";   // 彰化縣
        public const string NantouCounty = "10008";     // 南投縣
        public const string YunlinCounty = "10009";     // 雲林縣
        public const string ChiayiCounty = "10010";     // 嘉義縣
        public const string PingtungCounty = "10013";   // 屏東縣
        public const string TaitungCounty = "10014";    // 臺東縣
        public const string HualienCounty = "10015";    // 花蓮縣
        public const string PenghuCounty = "10016";     // 澎湖縣
        public const string KeelungCity = "10017";      // 基隆市
        public const string HsinchuCity = "10018";      // 新竹市
        public const string ChiayiCity = "10020";       // 嘉義市
        public const string LienchiangCounty = "09007"; // 連江縣
        public const string KinmenCounty = "09020";     // 金門縣
        public const string TaipeiCity = "63000";       // 臺北市
        public const string KaohsiungCity = "64000";    // 高雄市
        public const string NewTaipeiCity = "65000";    // 新北市
        public const string TaichungCity = "66000";     // 臺中市
        public const string TainanCity = "67000";       // 臺南市
        public const string TaoyuanCity = "68000";      // 桃園市

        /// <summary>
        /// 取得所有付款地/發票地代碼對照字典
        /// Get all place code mappings
        /// </summary>
        public static Dictionary<string, string> PlaceCodes = new()
        {
            { "10002", "宜蘭縣" }, { "10004", "新竹縣" }, { "10005", "苗栗縣" },
            { "10007", "彰化縣" }, { "10008", "南投縣" }, { "10009", "雲林縣" },
            { "10010", "嘉義縣" }, { "10013", "屏東縣" }, { "10014", "臺東縣" },
            { "10015", "花蓮縣" }, { "10016", "澎湖縣" }, { "10017", "基隆市" },
            { "10018", "新竹市" }, { "10020", "嘉義市" }, { "09007", "連江縣" },
            { "09020", "金門縣" }, { "63000", "臺北市" }, { "64000", "高雄市" },
            { "65000", "新北市" }, { "66000", "臺中市" }, { "67000", "臺南市" },
            { "68000", "桃園市" }
        };

        /// <summary>
        /// 驗證付款地/發票地代碼是否有效
        /// Validate if the place code is valid
        /// </summary>
        public static bool IsValidPlaceCode(string code)
        {
            return PlaceCodes.ContainsKey(code);
        }

        /// <summary>
        /// 取得付款地/發票地名稱
        /// Get place name by code
        /// </summary>
        public static string? GetPlaceName(string code)
        {
            return PlaceCodes.TryGetValue(code, out var name) ? name : null;
        }
    }
}