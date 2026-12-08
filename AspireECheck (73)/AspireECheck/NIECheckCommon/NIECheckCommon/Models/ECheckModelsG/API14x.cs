using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

///提回退票電子資料檔
namespace ECheck.Models.API14x
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 提回通知 API 請求訊息外層[cite: 16]
    /// URL: https://{銀行 host}/ECHECK_API/V1/msg/paidInfoReq[cite: 16]
    /// HTTP Method: POST[cite: 16]
    /// </summary>
    public class RetrieveReturnedRequest
    {
        /// <summary> 電子支票平台代碼，固定為 "9990000" </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } = "9990000"; //[cite: 16]

        /// <summary> 接收此API的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } = string.Empty; //[cite: 16]

        /// <summary> 系統交易識別碼，由電子支票平台編列 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } = string.Empty; //[cite: 16]

        /// <summary> 交易日期時間，格式yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } = string.Empty; //[cite: 16]

        /// <summary> 對帳日期，格式yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } = string.Empty; //[cite: 16]

        /// <summary> API交易明細資料內容區塊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } = null!; //[cite: 16]
    }
    public class RetrieveReturnedRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
        /// <summary> 對帳日期，格式yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } = default!;
    }
    /// <summary>
    /// 提回通知 API 回應訊息格式[cite: 16]
    /// </summary>
    public class RetrieveReturnedResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } = string.Empty; //[cite: 16]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } = string.Empty; //[cite: 16]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } = string.Empty; //[cite: 16]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } = string.Empty; //[cite: 16]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } = string.Empty; //[cite: 16]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } = string.Empty; //[cite: 16]
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    public class TransData
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public UserUnsignedData userUnsignedData { get; set; } = null!; //[cite: 16]
    }

    #endregion

    #region 3. 非簽章常規檢核區塊模型 (UserUnsignedData)

    public class UserUnsignedData
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(6, MinimumLength = 1, ErrorMessage = "{0}長度範圍 1~6")]
        [Display(Name = "提回退票電子資料筆數")]
        [JsonProperty("paidInfoN")]
        [JsonPropertyName("paidInfoN")]
        public string paidInfoN { get; set; } = string.Empty; //[cite: 16]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 1, ErrorMessage = "{0}長度範圍 1~14")]
        [Display(Name = "提回退票電子資料付款總金額")]
        [JsonProperty("paidInfoTotal")]
        [JsonPropertyName("paidInfoTotal")]
        public string paidInfoTotal { get; set; } = string.Empty; //[cite: 16]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "提回交換日")]
        [JsonProperty("paidInfoD")]
        [JsonPropertyName("paidInfoD")]
        public string paidInfoD { get; set; } = string.Empty; //[cite: 16]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [Display(Name = "提回行代號")]
        [JsonProperty("paidBkCod")]
        [JsonPropertyName("paidBkCod")]
        public string paidBkCod { get; set; } = string.Empty; //[cite: 16]

        // BUG FIX (2026-10-27): same width bug already found and fixed on the sibling field
        // API11.cs's UserUnsignedData.paidInfoFTP (see that field's own comment for the full history) -
        // a fixed 10-char length makes no sense for a host/IP ("192.168.10.107" = 14 chars), and this
        // API's OutGoingController is [ApiController]-decorated, so an action parameter of this type
        // gets automatic DataAnnotations model-binding validation - a real SFTP host value here would
        // 400 before any handler code runs, unlike the EF-SaveChangesAsync-only exposure the API11
        // sibling had. Widened to match: [StringLength(15, MinimumLength = 7)] - 15 fits a full
        // dotted-quad IPv4 ("255.255.255.255"), 7 is the shortest possible IPv4 ("1.1.1.1").
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(15, MinimumLength = 7, ErrorMessage = "{0}長度範圍 7~15 碼")]
        [Display(Name = "FTP 連結 IP")]
        [JsonProperty("paidInfoFTP")]
        [JsonPropertyName("paidInfoFTP")]
        public string paidInfoFTP { get; set; } = string.Empty; //[cite: 16]

        /// <summary>
        /// 7 碼銀行代碼_RET001 
        /// </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [Display(Name = "FTP 提回付款明細檔名")]
        [JsonProperty("paidInfoFile")]
        [JsonPropertyName("paidInfoFile")]
        public string paidInfoFile { get; set; } = string.Empty; //[cite: 16]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^\d{14}$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "提回付款明細檔時間戳記")]
        [JsonProperty("paidInfoFileTime")]
        [JsonPropertyName("paidInfoFileTime")]
        public string paidInfoFileTime { get; set; } = string.Empty; //[cite: 16]

        [StringLength(80, MinimumLength = 1, ErrorMessage = "{0}長度範圍 1~80")]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string? comment { get; set; } = "n/a"; //[cite: 16]
    }

    #endregion
}