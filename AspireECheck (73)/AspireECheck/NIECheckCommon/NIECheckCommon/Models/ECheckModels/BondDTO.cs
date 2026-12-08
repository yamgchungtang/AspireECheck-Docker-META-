using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// 押標金資料傳輸物件
    /// Bond (Tender Deposit) data transfer object
    /// </summary>
    /// <remarks>
    /// 用於交換投標押標金相關資訊，包含標案資料、招標機關、投標廠商等資訊。
    /// Used for exchanging tender deposit information including tender case, tendering authority, and bidder details.
    /// </remarks>
    public class BondDTO
    {

        /// <summary>
        /// 招標機關代碼 (必要欄位，長度 1-30)
        /// Tendering authority code (Required, length 1-30)
        /// </summary>
        /// <example>A123456789</example>
        [Required(ErrorMessage = "招標機關代碼為必要欄位")]
        [StringLength(30, MinimumLength = 1, ErrorMessage = "招標機關代碼長度必須在 1-30 字元之間")]
        [Display(Name = "招標機關代碼")]
        [JsonProperty("tenderingCode", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tenderingCode")]  // System.Text.Json
        public string TenderingCode { get; set; } = "00";

        /// <summary>
        /// 招標機關統一編號 (必要欄位，長度 8-10，無資料時空白)
        /// Tendering authority unified business number (Required, length 8-10, blank if no data)
        /// </summary>
        /// <example>12345678</example>
        /// <remarks>
        /// 台灣統一編號格式：8 位數字
        /// Taiwan UBN format: 8 digits
        /// </remarks>
        [Required(ErrorMessage = "招標機關統一編號為必要欄位")]
        [StringLength(10, MinimumLength = 8, ErrorMessage = "招標機關統一編號長度必須在 8-10 字元之間")]
        [RegularExpression(@"^\d{8,10}$|^$", ErrorMessage = "招標機關統一編號格式必須為 8-10 位數字，或空白")]
        [Display(Name = "招標機關統一編號")]
        [JsonProperty("tenderingID", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tenderingID")]  // System.Text.Json
        public string TenderingID { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        /// <summary>
        /// 招標機關名稱
        /// </summary>
        [Required(ErrorMessage = "招標傳輸次數為必要欄位")]
        [StringLength(80, MinimumLength = 1, ErrorMessage = "招標傳輸次數必須為 1-80 碼")]
        [Display(Name = "招標機關名稱")]
        [JsonProperty("tenderingName", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tenderingName")]  // System.Text.Json
        public string TenderingName { get; set; } = "N/A";

        /// <summary>
        /// 標案案號 (必要欄位，長度 1-30)
        /// Tender case number (Required, length 1-30)
        /// </summary>
        /// <example>A12345678901234567890</example>
        [Required(ErrorMessage = "標案案號為必要欄位")]
        [StringLength(30, MinimumLength = 1, ErrorMessage = "標案案號長度必須在 1-30 字元之間")]
        [Display(Name = "標案案號")]
        [JsonProperty("tender", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tender")]  // System.Text.Json
        public string Tender { get; set; } = "00";


        /// <summary>
        /// 招標機關名稱
        /// </summary>
        [Required(ErrorMessage = "標案名稱為必要欄位")]
        [StringLength(80, MinimumLength = 1, ErrorMessage = "標案名稱必須為 1-80 碼")]
        [Display(Name = "標案名稱")]
        [JsonProperty("tenderName", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tenderName")]  // System.Text.Json
        public string TenderName { get; set; } = "N/A";

        /// <summary>
        /// 招標傳輸次數 (公告序號) (必要欄位，固定 2 碼)
        /// Tender transmission count (announcement serial number) (Required, fixed 2 characters)
        /// </summary>
        /// <example>01</example>
        [Required(ErrorMessage = "招標傳輸次數為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "招標傳輸次數必須為 2 碼")]
        [RegularExpression(@"^\d{2}$", ErrorMessage = "招標傳輸次數格式必須為 2 位數字")]
        [Display(Name = "招標傳輸次數")]
        [JsonProperty("tenderNo", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tenderNo")]  // System.Text.Json
        public string TenderNo { get; set; } = "00";

        [Required(ErrorMessage = "招標機關銀行代號為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "招標機關銀行代號")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "招標機關銀行代號為 7 位數字")]
        [Display(Name = "招標機關銀行代號")]
        [JsonProperty("tenderingBK", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tenderingBK")]  // System.Text.Json
        public string TenderingBK { get; set; } = "0000000";

        [Required(ErrorMessage = "招標機關銀行帳號為必要欄位")]
        [StringLength(16, MinimumLength = 9, ErrorMessage = "招標機關銀行帳號必須為 9-16 碼")]
        [Display(Name = "招標機關銀行帳號")]
        [JsonProperty("tenderingAcct", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("tenderingAcct")]  // System.Text.Json
        public string TenderingAcct { get; set; } = "000000000";

        ///// <summary>
        ///// 投標廠商統一編號 (必要欄位，長度 8-10)
        ///// Bidder's unified business number (Required, length 8-10)
        ///// </summary>
        ///// <example>12345678</example>
        ///// <remarks>
        ///// 台灣統一編號格式：8 位數字
        ///// Taiwan UBN format: 8 digits
        ///// </remarks>
        //[Required(ErrorMessage = "投標廠商統一編號為必要欄位")]
        //[StringLength(10, MinimumLength = 8, ErrorMessage = "投標廠商統一編號長度必須在 8-10 字元之間")]
        //[RegularExpression(@"^\d{8,10}$", ErrorMessage = "投標廠商統一編號格式必須為 8-10 位數字")]
        //[Display(Name = "投標廠商統一編號")]
        //public string Bidders { get; set; } = string.Empty;

        ///// <summary>
        ///// 投標廠商入帳帳號 (必要欄位，固定 16 碼)
        ///// Bidder's account number (Required, fixed 16 characters)
        ///// </summary>
        ///// <example>1234567890123456</example>
        //[Required(ErrorMessage = "投標廠商入帳帳號為必要欄位")]
        //[StringLength(16, MinimumLength = 16, ErrorMessage = "投標廠商入帳帳號必須為 16 碼")]
        //[RegularExpression(@"^\d{16}$", ErrorMessage = "投標廠商入帳帳號格式必須為 16 位數字")]
        //[Display(Name = "投標廠商入帳帳號")]
        //public string BiddersAccount { get; set; } = string.Empty;
    }

    /// <summary>
    /// 包含押標金陣列的資料傳輸物件
    /// Data transfer object containing bonds array
    /// </summary>
    /// <remarks>
    /// 當無押標金資料時，Bonds 可為 null 或空陣列。
    /// When there is no bond data, Bonds can be null or empty array.
    /// </remarks>
    public class BondsContainerDTO
    {
        /// <summary>
        /// 押標金資料陣列 (選填，無資料時可為 null)
        /// Bonds data array (Optional, can be null if no data)
        /// </summary>
        [Display(Name = "押標金資料")]
        public List<BondDTO>? Bonds { get; set; }
    }

    /// <summary>
    /// 押標金查詢條件 DTO
    /// Bond query criteria DTO
    /// </summary>
    public class BondQueryDTO
    {
        /// <summary>
        /// 標案案號 (部分比對)
        /// Tender case number (partial match)
        /// </summary>
        [StringLength(30)]
        [Display(Name = "標案案號")]
        public string? Tender { get; set; }

        /// <summary>
        /// 招標機關代碼 (部分比對)
        /// Tendering authority code (partial match)
        /// </summary>
        [StringLength(30)]
        [Display(Name = "招標機關代碼")]
        public string? TenderingCode { get; set; }

        /// <summary>
        /// 招標機關統一編號 (精確比對)
        /// Tendering authority UBN (exact match)
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [RegularExpression(@"^\d{8,10}$", ErrorMessage = "招標機關統一編號格式必須為 8-10 位數字")]
        [Display(Name = "招標機關統一編號")]
        public string? TenderingID { get; set; }

        /// <summary>
        /// 投標廠商統一編號 (精確比對)
        /// Bidder's UBN (exact match)
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [RegularExpression(@"^\d{8,10}$", ErrorMessage = "投標廠商統一編號格式必須為 8-10 位數字")]
        [Display(Name = "投標廠商統一編號")]
        public string? Bidders { get; set; }

        /// <summary>
        /// 投標廠商入帳帳號 (精確比對)
        /// Bidder's account number (exact match)
        /// </summary>
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "投標廠商入帳帳號格式必須為 16 位數字")]
        [Display(Name = "投標廠商入帳帳號")]
        public string? BiddersAccount { get; set; }

        /// <summary>
        /// 招標傳輸次數 (精確比對)
        /// Tender transmission count (exact match)
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^\d{2}$", ErrorMessage = "招標傳輸次數格式必須為 2 位數字")]
        [Display(Name = "招標傳輸次數")]
        public string? TenderNo { get; set; }
    }

    /// <summary>
    /// 押標金建立/更新回應 DTO
    /// Bond create/update response DTO
    /// </summary>
    public class BondResponseDTO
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
        /// 建立/更新的押標金資料
        /// Created/updated bond data
        /// </summary>
        [Display(Name = "押標金資料")]
        public BondDTO? Data { get; set; }
    }

    /// <summary>
    /// 押標金批次操作 DTO
    /// Bond batch operation DTO
    /// </summary>
    public class BondBatchDTO
    {
        /// <summary>
        /// 押標金資料陣列
        /// Bonds data array
        /// </summary>
        [Required(ErrorMessage = "押標金資料陣列為必要欄位")]
        [MinLength(1, ErrorMessage = "至少需要一筆押標金資料")]
        [Display(Name = "押標金資料")]
        public List<BondDTO> Bonds { get; set; } = new();
    }

    /// <summary>
    /// 押標金批次操作回應 DTO
    /// Bond batch operation response DTO
    /// </summary>
    public class BondBatchResponseDTO
    {
        /// <summary>
        /// 操作是否成功
        /// Whether the operation succeeded
        /// </summary>
        [Display(Name = "成功")]
        public bool Success { get; set; }

        /// <summary>
        /// 成功處理的筆數
        /// Number of successfully processed records
        /// </summary>
        [Display(Name = "成功筆數")]
        public int SuccessCount { get; set; }

        /// <summary>
        /// 失敗處理的筆數
        /// Number of failed records
        /// </summary>
        [Display(Name = "失敗筆數")]
        public int FailureCount { get; set; }

        /// <summary>
        /// 錯誤訊息列表
        /// List of error messages
        /// </summary>
        [Display(Name = "錯誤訊息")]
        public List<string> Errors { get; set; } = new();

        /// <summary>
        /// 處理的押標金資料
        /// Processed bond data
        /// </summary>
        [Display(Name = "押標金資料")]
        public List<BondDTO> Data { get; set; } = new();
    }
}
