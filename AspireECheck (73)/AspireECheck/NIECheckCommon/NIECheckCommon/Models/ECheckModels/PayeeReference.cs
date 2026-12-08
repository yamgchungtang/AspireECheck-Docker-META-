using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// 受款人參考資料實體模型，繼承自 UnsignedDataPayload7_1。
    /// 用於儲存與驗證 eCheck 受款人的基本資訊。
    /// </summary>
    public class PayeeReference : UnsignedDataPayload7_1
    {
        /// <summary>
        /// 唯一識別碼 (Primary Key)。
        /// </summary>
        public Int64 Id { get; set; }

        /// <summary>
        /// 執票人（受款人）姓名。
        /// </summary>
        [JsonProperty("holderName")]
        [Required(ErrorMessage = "執票人姓名")]
        [Display(Name = "執票人姓名")]
        public string holderName { get; set; } = "";

        /// <summary>
        /// 參考計數，紀錄該受款人被使用的次數。預設值為 0。
        /// </summary>
        [JsonProperty("refCount")]
        [Display(Name = "參考計數")]
        public uint refCount { get; set; } = 0;

        /// <summary>
        /// 最後一次參考或使用該資料的時間。
        /// </summary>
        [JsonProperty("lastRef")]
        [Display(Name = "最後參考")]
        public DateTimeOffset? lastRef { get; set; } = null;

        /// <summary>
        /// 發票人帳號（支存帳號）。固定長度需為 9 碼。
        /// </summary>
        [Display(Name = "發票人帳號(支存帳號)為必填欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Required(ErrorMessage = "發票人帳號(支存帳號)")]
        public string drwrAcctNo { get; set; } = "";

        /// <summary>
        /// 付款行代號。固定長度需為 9 碼，且必須符合特定金融機構編碼格式。
        /// </summary>
        [Required(ErrorMessage = "付款行代號為必填欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "付款行代號長度必須為 9 碼")]
        [RegularExpression(@"^(01|03|04|05|07|08|14|19|20|21)\d{7}$", ErrorMessage = "付款行代號格式錯誤")]
        [Display(Name = "付款行代號")]
        public string payingBkCod { get; set; } = string.Empty;
    }

    /// <summary>
    /// 受款人參考資料查詢物件。
    /// 用於封裝查詢 API 的篩選條件，支援時間區間、戶名及帳號比對。
    /// </summary>
    public class PayeeReferenceQuery
    {
        /// <summary>
        /// 查詢條件：執票人姓名。
        /// </summary>
        [JsonProperty("holderName")]
        [Required(ErrorMessage = "執票人姓名")]
        [Display(Name = "執票人姓名")]
        public string? holderName { get; set; } = null;

        /// <summary>
        /// 查詢條件：參考計數。
        /// </summary>
        [JsonProperty("refCount")]
        [Display(Name = "參考計數")]
        public uint? refCount { get; set; } = null;

        /// <summary>
        /// 查詢條件：最後參考時間的起始點（大於或等於此時間）。
        /// </summary>
        [JsonProperty("lastRefBegin")]
        [Display(Name = "最後參考起始點")]
        public DateTimeOffset? lastRefBegin { get; set; } = null;

        /// <summary>
        /// 查詢條件：最後參考時間的結束點（小於或等於此時間）。
        /// </summary>
        [JsonProperty("lastRefEnd")]
        [Display(Name = "最後參考結束點")]
        public DateTimeOffset? lastRefEnd { get; set; } = null;

        /// <summary>
        /// 查詢條件：發票人帳號（支存帳號）。
        /// </summary>
        [Display(Name = "發票人帳號(支存帳號)為必填欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Required(ErrorMessage = "發票人帳號(支存帳號)")]
        public string? drwrAcctNo { get; set; } = null;

        /// <summary>
        /// 查詢條件：付款行代號。
        /// </summary>
        [Required(ErrorMessage = "付款行代號為必填欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "付款行代號長度必須為 9 碼")]
        [RegularExpression(@"^(01|03|04|05|07|08|14|19|20|21)\d{7}$", ErrorMessage = "付款行代號格式錯誤")]
        [Display(Name = "付款行代號")]
        public string? payingBkCod { get; set; } = null;

        /// <summary>
        /// 查詢條件：提示行代號（固定 7 碼）。
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        [Display(Name = "提示行代號")]
        public string? payeeBkCod { get; set; } = null;

        /// <summary>
        /// 查詢條件：執票人帳號（受款人之銀行帳號）。
        /// 應右靠左補 0，總長度需為 16 位。
        /// </summary>
        [StringLength(16, MinimumLength = 5)]
        [Required]
        [Display(Name = "執票人帳號")]
        public string? payeeAcctInfo { get; set; } = null;

        /// <summary>
        /// 查詢條件：執票人身份識別代碼。
        /// "01": 企業戶統編, "02": 個人戶手機, "03": 個人戶戶名, "04": 個人戶統編後 4 碼。
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "執票人身份識別代碼")]
        public string? payeeNo { get; set; } = null;

        /// <summary>
        /// 查詢條件：執票人身份資訊。
        /// 依據身份識別代碼填寫內容（如統編或手機）。若涉及中文需採 CNS11643 編碼後進行 Base64 轉換。
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        [Display(Name = "執票人身份資訊")]
        public string? payeeIdNo { get; set; } = null;
    }

    /// <summary>
    /// 受款人參考資料查詢物件（支援分頁）。繼承 <see cref="PayeeReferenceQuery"/> 並新增 Page、PageSize。
    /// </summary>
    public class PayeeReferenceQueryEx : PayeeReferenceQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
}