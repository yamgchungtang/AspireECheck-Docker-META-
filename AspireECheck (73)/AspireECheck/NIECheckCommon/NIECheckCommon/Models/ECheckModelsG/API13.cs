using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace ECheck.Models.API13
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 查詢招標機關銀行代號及帳號 API 請求訊息外層[cite: 18]
    /// URL (A): https://{echeck-host}/ECHECK_API/V1/deposit/getPccUnitInfo[cite: 18]
    /// URL (B): {政府採購網之URL}/ECHECK_API/V1/deposit/getPccUnitInfo[cite: 18]
    /// HTTP Method: POST[cite: 18]
    /// </summary>
    public class GetPccUnitInfoRequest
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } = default!; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } = "9990000"; 

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } = null!; //[cite: 18]
    }
    public class GetPccUnitInfoRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
    }
    /// <summary>
    /// 查詢招標機關銀行代號及帳號 API 回應訊息格式[cite: 18]
    /// </summary>
    public class GetPccUnitInfoResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } = string.Empty; //[cite: 18]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } = string.Empty; //[cite: 18]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } = string.Empty; //[cite: 18]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } = string.Empty; //[cite: 18]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } = string.Empty; //[cite: 18]

        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "押標金資料")]
        [JsonProperty("bonds")]
        [JsonPropertyName("bonds")]
        public Bonds bonds { get; set; } = null!; //[cite: 18]
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    public class TransData
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public UserUnsignedData userUnsignedData { get; set; } = null!; //[cite: 18]
    }

    #endregion

    #region 3. 非簽章常規檢核區塊模型 (UserUnsignedData)

    public class UserUnsignedData
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(30, MinimumLength = 1)]
        [Display(Name = "招標機關代碼")]
        [JsonProperty("tenderingCode")]
        [JsonPropertyName("tenderingCode")]
        public string tenderingCode { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(30, MinimumLength = 1)]
        [Display(Name = "標案案號")]
        [JsonProperty("tender")]
        [JsonPropertyName("tender")]
        public string tender { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "招標傳輸次數")]
        [JsonProperty("tenderNo")]
        [JsonPropertyName("tenderNo")]
        public string tenderNo { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "投標廠商統一編號")]
        [JsonProperty("bidders")]
        [JsonPropertyName("bidders")]
        public string bidders { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "申購者統編/身分證字號")]
        [JsonProperty("applicationID")]
        [JsonPropertyName("applicationID")]
        public string applicationID { get; set; } = string.Empty; //[cite: 18]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "申購者姓名")]
        [JsonProperty("applicationName")]
        [JsonPropertyName("applicationName")]
        public string applicationName { get; set; } = string.Empty; //[cite: 18]

        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string? comment { get; set; } = "n/a"; //[cite: 18]
    }

    #endregion

    #region 4. 共用模型 (Bonds)

    public class Bonds
    {
        [Required]
        [StringLength(30, MinimumLength = 1)]
        [JsonProperty("tenderingCode")]
        public string tenderingCode { get; set; }

        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("tenderingID")]
        public string tenderingID { get; set; }

        [Required]
        [StringLength(80, MinimumLength = 1)]
        [JsonProperty("tenderingName")]
        public string tenderingName { get; set; }

        [Required]
        [StringLength(30, MinimumLength = 1)]
        [JsonProperty("tender")]
        public string tender { get; set; }

        [Required]
        [StringLength(80, MinimumLength = 1)]
        [JsonProperty("tenderName")]
        public string tenderName { get; set; }

        [Required]
        [StringLength(2, MinimumLength = 2)]
        [JsonProperty("tenderNo")]
        public string tenderNo { get; set; }

        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("tenderingBK")]
        public string tenderingBK { get; set; }

        [Required]
        [StringLength(16, MinimumLength = 9)]
        [JsonProperty("tenderingAcct")]
        public string tenderingAcct { get; set; }

        [Required]
        [StringLength(14, MinimumLength = 14)]
        [JsonProperty("payNotAfter")]
        public string payNotAfter { get; set; }

        [Required]
        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("bidders")]
        public string bidders { get; set; }

        [Required]
        [StringLength(80, MinimumLength = 1)]
        [JsonProperty("biddersName")]
        public string biddersName { get; set; }

        [Required]
        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("applicationID")]
        public string applicationID { get; set; }

        [Required]
        [StringLength(1068, MinimumLength = 1)]
        [JsonProperty("applicationName")]
        public string applicationName { get; set; }

        [Required]
        [StringLength(80, MinimumLength = 1)]
        [JsonProperty("proofName")]
        public string proofName { get; set; }

        [Required]
        [StringLength(50, MinimumLength = 1)]
        [JsonProperty("proofNumber")]
        public string proofNumber { get; set; }

        [Required]
        [StringLength(8, MinimumLength = 8)]
        [JsonProperty("proofDate")]
        public string proofDate { get; set; }

        [StringLength(80, MinimumLength = 1)]
        [JsonProperty("comment")]
        public string comment { get; set; } = "n/a";
    }

    #endregion
}