using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace ECheck.Models.API08
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 帳號戶名查詢 API 請求訊息外層[cite: 11]
    /// </summary>
    public class HoldersCheckRequest
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } = string.Empty;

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
        public string seqNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } = null!;
    }
    public class HoldersCheckRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
    }
    /// <summary>
    /// 帳號戶名查詢 API 回應訊息格式[cite: 11]
    /// </summary>
    public class HoldersCheckResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase,IValidatableObject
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

        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "遮罩戶名")]
        [JsonProperty("maskName")]
        [JsonPropertyName("maskName")]
        public string? maskName { get; set; }

        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$")]
        [Display(Name = "實際執票行代號")]
        [JsonProperty("actpayeeBk")]
        [JsonPropertyName("actpayeeBk")]
        public string? actpayeeBk { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // API(B) 若 rCode="0000" 則 maskName 與 actpayeeBk 為必要[cite: 11]
            if (rCode == "0000")
            {
                if (string.IsNullOrWhiteSpace(maskName))
                    yield return new ValidationResult("當 rCode 為 0000 時，maskName 為必要欄位", new[] { nameof(maskName) });

                if (string.IsNullOrWhiteSpace(actpayeeBk))
                    yield return new ValidationResult("當 rCode 為 0000 時，actpayeeBk 為必要欄位", new[] { nameof(actpayeeBk) });
            }
        }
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
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "提示行代號")]
        [JsonProperty("payeeBkCod")]
        [JsonPropertyName("payeeBkCod")]
        public string payeeBkCod { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "{0}長度必須為 16 碼")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "{0}必須為 16 碼數字")]
        [Display(Name = "執票人帳號")]
        [JsonProperty("payeeAcctInfo")]
        [JsonPropertyName("payeeAcctInfo")]
        public string payeeAcctInfo { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(0[1-6])$", ErrorMessage = "{0}必須為 01 到 06 之間的代碼")]
        [Display(Name = "執票人身分識別代碼")]
        [JsonProperty("payeeNo")]
        [JsonPropertyName("payeeNo")]
        public string payeeNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1078, MinimumLength = 4, ErrorMessage = "{0}長度範圍 4~1078")]
        [Display(Name = "執票人身份資訊")]
        [JsonProperty("payeeIdNo")]
        [JsonPropertyName("payeeIdNo")]
        public string payeeIdNo { get; set; } = string.Empty;
    }

    #endregion
}