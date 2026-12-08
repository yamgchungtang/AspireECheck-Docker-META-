using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace ECheck.Models.API06
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 變更提示日申請 API 請求訊息外層[cite: 9]
    /// URL: https://{echeck-host}/ECHECK_API/V1/apply/chgECheckClrD[cite: 9]
    /// HTTP Method: POST[cite: 9]
    /// </summary>
    public class ChgECheckClrDRequest
    {
        /// <summary> 發送此API的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } //[cite: 9]

        /// <summary> 電子支票平台代號，固定為 "9990000" </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } = "9990000"; //[cite: 9]

        /// <summary> 系統交易編號，7碼數字，由此API交易發動行編列 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } //[cite: 9]

        /// <summary> 交易日期時間，格式yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } //[cite: 9]

        /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "重送交易註記")]
        [JsonProperty("flagType")]
        [JsonPropertyName("flagType")]
        public bool flagType { get; set; } = false; //[cite: 9]

        /// <summary> API交易明細資料內容區塊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } //[cite: 9]
    }
    public class ChgECheckClrDRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
        /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "重送交易註記")]
        [JsonProperty("flagType")]
        [JsonPropertyName("flagType")]
        public bool flagType { get; set; } = false; //[cite: 9]
    }
    /// <summary>
    /// 變更提示日申請 API 回應訊息格式[cite: 9]
    /// </summary>
    public class ChgECheckClrDResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        ///// <summary> 同請求訊息的發送行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } //[cite: 9]

        ///// <summary> 同請求訊息的目的行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } //[cite: 9]

        ///// <summary> 同請求訊息的系統交易識別碼 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } //[cite: 9]

        ///// <summary> 同請求訊息的交易日期時間 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } //[cite: 9]

        ///// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } //[cite: 9]

        ///// <summary> 回應代碼的中文訊息說明 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } //[cite: 9]

        /// <summary> 對帳日期，指此筆交易的報表對帳營業日期 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } //[cite: 9]
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    /// <summary>
    /// JSON 格式交易資料內容 (變更提示日申請專用)[cite: 9]
    /// </summary>
    public class TransData
    {
        /// <summary> 電子支票交易中無需簽章與加密欄位 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public UserUnsignedData userUnsignedData { get; set; } //[cite: 9]
    }

    #endregion

    #region 3. 非簽章常規檢核區塊模型 (UserUnsignedData)

    /// <summary>
    /// 電子支票交易中無需簽章與加密之內容[cite: 9]
    /// </summary>
    public class UserUnsignedData
    {
        /// <summary> 電子支票基本資訊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "電子支票基本資訊")]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } //[cite: 9]

        /// <summary> 欲提示日期，格式為 yyyyMMdd (如暫不提示則為 "99999999") </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [Display(Name = "欲提示日期")]
        [JsonProperty("prsnClrgD")]
        [JsonPropertyName("prsnClrgD")]
        public string prsnClrgD { get; set; } //[cite: 9]

        /// <summary> 附言欄，無資料時可省略 </summary>
        [StringLength(80)]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string comment { get; set; } = "n/a"; //[cite: 9]
    }

    /// <summary>
    /// 電子支票基本資訊共用結構[cite: 9]
    /// </summary>
    public class CheckBaseInfo
    {
        /// <summary> 支票號碼 (前2位英文字軌 + 後7位數字) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "{0}固定為 9 碼")]
        [RegularExpression(@"^[A-Z]{2}\d{7}$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "支票號碼")]
        [JsonProperty("checkNo")]
        [JsonPropertyName("checkNo")]
        public string checkNo { get; set; } //[cite: 9]

        /// <summary> 支票票載發票日，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}必須為 8 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; } //[cite: 9]

        /// <summary> 幣別代號，固定使用 "TWD" 台幣 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression(@"^TWD$", ErrorMessage = "{0}固定使用 'TWD'")]
        [Display(Name = "幣別代號")]
        [JsonProperty("currCod")]
        [JsonPropertyName("currCod")]
        public string currCod { get; set; } = "TWD"; //[cite: 9]

        /// <summary> 支票金額 (整數，單位：元) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Range(1, 9999999999, ErrorMessage = "{0}金額超出範圍")]
        [Display(Name = "金額")]
        [JsonProperty("amt")]
        [JsonPropertyName("amt")]
        public long amt { get; set; } //[cite: 9]

        /// <summary> 支票種類 (61:電子支票, 62:電子本行支票) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(61|62)$", ErrorMessage = "{0}必須為 '61' 或 '62'")]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; } //[cite: 9]

        /// <summary> 付款行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; } //[cite: 9]

        /// <summary> 發票人於付款行開立之支票存款帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [RegularExpression(@"^\d{1,9}$")]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; } //[cite: 9]
    }

    #endregion
}