using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace ECheck.Models.API09
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 提示通知 API 請求訊息外層[cite: 14]
    /// URL: https://{銀行 host}/ECHECK_API/V1/msg/prsnClrgReq[cite: 14]
    /// HTTP Method: POST[cite: 14]
    /// </summary>
    public class PrsnClrgReqRequest
    {
        /// <summary> 電子支票平台代號，固定為 "9990000" </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } = "9990000"; //[cite: 14]

        /// <summary> 接收此API的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } = string.Empty; //[cite: 14]

        /// <summary> 系統交易識別碼，由電子支票平台編列 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } = string.Empty; //[cite: 14]

        /// <summary> 交易日期時間，格式yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } = string.Empty; //[cite: 14]

        /// <summary> 對帳日期，格式yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } = string.Empty; //[cite: 14]

        /// <summary> API交易明細資料內容區塊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } = null!;
    }
    public class PrsnClrgReqRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
        /// <summary> 對帳日期，格式yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } = null!;
    }
    /// <summary>
    /// 提示通知 API 回應訊息格式[cite: 14]
    /// </summary>
    public class PrsnClrgReqResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } = string.Empty;

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } = string.Empty;

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } = string.Empty;

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } = string.Empty;

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } = string.Empty;

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } = string.Empty;
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    public class TransData
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public UserUnsignedData userUnsignedData { get; set; } = null!;
    }

    #endregion

    #region 3. 非簽章常規檢核區塊模型 (UserUnsignedData)

    public class UserUnsignedData
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(6, MinimumLength = 1, ErrorMessage = "{0}長度範圍 1~6")]
        [Display(Name = "應提示交換筆數")]
        [JsonProperty("prsnClrgN")]
        [JsonPropertyName("prsnClrgN")]
        public string prsnClrgN { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 1, ErrorMessage = "{0}長度範圍 1~14")]
        [Display(Name = "應提示交換總金額")]
        [JsonProperty("prsnClrgTotal")]
        [JsonPropertyName("prsnClrgTotal")]
        public string prsnClrgTotal { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "提示交換日")]
        [JsonProperty("prsnClrgD")]
        [JsonPropertyName("prsnClrgD")]
        public string prsnClrgD { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字（3碼銀行代碼+4碼分行代碼）")]
        [Display(Name = "提示行代號")]
        [JsonProperty("payeeBkCod")]
        [JsonPropertyName("payeeBkCod")]
        public string payeeBkCod { get; set; } = string.Empty;

        // Was [StringLength(10, MinimumLength = 10)] - a fixed-10 length makes no sense for a
        // host/IP (IssueController.PresentOneBank assigns this from _config["CenterSFTPServer"], e.g.
        // "192.168.10.107" = 14 chars) and rejected every real request with a 400 before
        // SendPresentOneBank1 ever ran. Matches CheckInfo8_1.prsnClrgFTP (ExchangeModels.cs), the class
        // this same value actually flows through server-side.
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(15, MinimumLength = 7, ErrorMessage = "{0}長度範圍 7~15 碼")]
        [Display(Name = "FTP 連結 IP")]
        [JsonProperty("prsnClrgFTP")]
        [JsonPropertyName("prsnClrgFTP")]
        public string prsnClrgFTP { get; set; } = string.Empty;

        /// <summary>
        /// 7 碼銀行代碼_AVP002
        /// </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 17 碼")]
        [Display(Name = "FTP 應提示交換明細檔")]
        [JsonProperty("prsnClrgFile")]
        [JsonPropertyName("prsnClrgFile")]
        public string prsnClrgFile { get; set; } = string.Empty;

        // 2026-10-23 修正（第二次）：第一次把這裡改成 25 碼是錯的，使用者已確認
        // StringLength(14,14) 本來就是對的、必須保持，並已把 CheckInfo8_1
        // （ExchangeModels.cs）自己重複宣告、從 ECheck.Models.API09.UserUnsignedData
        // 繼承而來的那一份 prsnClrgFileTime 定義整段註解掉，改以這裡的定義為唯一權威。
        // 真正打錯的其實是下面的 [RegularExpression]：原本要求 ISO-8601-with-offset
        // 格式（例如 "2026-10-23T15:30:45+08:00"）剛好是 25 個字元，跟 StringLength(14,14)
        // 互相矛盾。已改成跟同檔其他「時間戳記」欄位（例如
        // API10.UserUnsignedData.prsnClrgConfTime）相同的 14 碼純數字格式 yyyyMMddHHmmss，
        // 跟 StringLength(14,14) 一致。
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^\d{14}$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "應提示交換明細檔時間戳記")]
        [JsonProperty("prsnClrgFileTime")]
        [JsonPropertyName("prsnClrgFileTime")]
        public string prsnClrgFileTime { get; set; } = string.Empty;

        [StringLength(80, MinimumLength = 1, ErrorMessage = "{0}長度範圍 1~80")]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string? comment { get; set; } = "n/a";
    }

    #endregion
}