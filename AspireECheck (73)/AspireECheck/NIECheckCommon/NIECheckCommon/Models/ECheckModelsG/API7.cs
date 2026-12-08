using AutoMapper;
using ECheck.Models.API04;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ECheck.Models.API07
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 查詢申請 API 請求訊息外層[cite: 10]
    /// URL: https://{echeck-host}/ECHECK_API/V1/inquiry/txnECheck[cite: 10]
    /// HTTP Method: POST[cite: 10]
    /// </summary>
    public class TxnECheckRequest
    {
        /// <summary> 發送此API的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } //[cite: 10]

        /// <summary> 電子支票平台代號，固定為 "9990000" </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } = "9990000"; //[cite: 10]

        /// <summary> 系統交易編號，7碼數字，當日不得重複 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } //[cite: 10]

        /// <summary> 交易日期時間，格式yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } //[cite: 10]

        /// <summary> 交易型態 (01:電子支票資訊查詢, 02:單一電子支票交易歷程查詢) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(01|02)$", ErrorMessage = "{0}必須為 01 或 02")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } //[cite: 10]

        /// <summary> API交易明細資料內容區塊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public ReqTransData TransData { get; set; } //[cite: 10]
    }
    public class TxnECheckRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
        /// <summary> 交易型態 (01:電子支票資訊查詢, 02:單一電子支票交易歷程查詢) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(01|02)$", ErrorMessage = "{0}必須為 01 或 02")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } = default!;
    }
    /// <summary>
    /// 查詢申請 API 回應訊息格式[cite: 10]
    /// </summary>
    public class TxnECheckResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        ///// <summary> 同請求訊息的發送行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } //[cite: 10]

        ///// <summary> 同請求訊息的目的行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } //[cite: 10]

        ///// <summary> 同請求訊息的系統交易識別碼 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } //[cite: 10]

        ///// <summary> 同請求訊息的交易日期時間 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } //[cite: 10]

        ///// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } //[cite: 10]

        ///// <summary> 回應代碼的中文訊息說明 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } //[cite: 10]

        /// <summary> 交易型態 (01:支票資訊查詢結果, 02:單一支票交易歷程查詢結果) </summary>
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } //[cite: 10]

        /// <summary> 支票資訊查詢結果 (txType='01'且rCode='0000'時存在) </summary>
        [Display(Name = "支票資訊查詢結果")]
        [JsonProperty("qryCheckResult")]
        [JsonPropertyName("qryCheckResult")]
        public QryCheckResult qryCheckResult { get; set; } //[cite: 10]

        /// <summary> 單一支票交易歷程查詢結果 (txType='02'且rCode='0000'時存在) </summary>
        [Display(Name = "單一支票交易歷程查詢結果")]
        [JsonProperty("checkTxResult")]
        [JsonPropertyName("checkTxResult")]
        public CheckTxResult checkTxResult { get; set; } //[cite: 10]
    }

    #endregion

    #region 2. 請求核心內容模型 (Request TransData 區段)

    public class ReqTransData
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public ReqUserUnsignedData userUnsignedData { get; set; } //[cite: 10]
    }

    public class ReqUserUnsignedData
    {
        /// <summary> 查詢人角色 (01:發票人, 02:執票人, 03:背書人, 04:被背書人) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(01|02|03|04)$")]
        [Display(Name = "查詢人角色")]
        [JsonProperty("qryRole")]
        [JsonPropertyName("qryRole")]
        public string qryRole { get; set; } //[cite: 10]

        /// <summary> 查詢人銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "查詢人銀行代號")]
        [JsonProperty("qryBkCod")]
        [JsonPropertyName("qryBkCod")]
        public string qryBkCod { get; set; } //[cite: 10]

        /// <summary> 查詢人的銀行帳號 (9~16碼，右靠左補0) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 9)]
        [Display(Name = "查詢人銀行帳號")]
        [JsonProperty("qryAcctNo")]
        [JsonPropertyName("qryAcctNo")]
        public string qryAcctNo { get; set; } //[cite: 10]

        /// <summary> 查詢日期類型 (01:發票日查詢, 02:交易日查詢) </summary>
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "查詢日期類型")]
        [JsonProperty("qryDateType")]
        [JsonPropertyName("qryDateType")]
        public string? qryDateType { get; set; } //[cite: 10]

        /// <summary> 查詢日期起，格式yyyyMMdd </summary>
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "查詢日期起")]
        [JsonProperty("inquBegD")]
        [JsonPropertyName("inquBegD")]
        public string? inquBegD { get; set; } //[cite: 10]

        /// <summary> 查詢日期迄，格式yyyyMMdd </summary>
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "查詢日期迄")]
        [JsonProperty("inquEndD")]
        [JsonPropertyName("inquEndD")]
        public string? inquEndD { get; set; } //[cite: 10]

        /// <summary> 支票交易歷程查詢指定之支票資訊 (txType='02'時必要) </summary>
        [Display(Name = "支票查詢資訊")]
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public ReqCheckInfo? checkInfo { get; set; } //[cite: 10]
    }

    /// <summary> 請求用之指定支票資訊 </summary>
    public class ReqCheckInfo
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "支票號碼")]
        [JsonProperty("checkNo")]
        [JsonPropertyName("checkNo")]
        public string checkNo { get; set; } //[cite: 10]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; } //[cite: 10]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; } //[cite: 10]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; } //[cite: 10]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; } //[cite: 10]
    }

    #endregion

    #region 3. 回應核心內容模型 (Response txType="01" 支票資訊查詢結果)

    public class QryCheckResult
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Range(1, 99999)]
        [Display(Name = "支票資訊筆數")]
        [JsonProperty("recordNum")]
        [JsonPropertyName("recordNum")]
        public int recordNum { get; set; } //[cite: 10]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "支票資訊查詢結果清單")]
        [JsonProperty("checkList")]
        [JsonPropertyName("checkList")]
        public List<QryCheckListItem> checkList { get; set; } //[cite: 10]
    }

    public class QryCheckListItem
    {
        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public QryCheckBaseInfo checkBaseInfo { get; set; } //[cite: 10]

        [Required]
        [JsonProperty("payeeInfo")]
        [JsonPropertyName("payeeInfo")]
        public QryPayeeInfo payeeInfo { get; set; } //[cite: 10]

        [Required]
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public ResCheckInfo checkInfo { get; set; } //[cite: 10]

        [JsonProperty("bonds")]
        [JsonPropertyName("bonds")]
        public Bonds bonds { get; set; } //[cite: 10]

        [JsonProperty("bankCheck")]
        [JsonPropertyName("bankCheck")]
        public BankCheck bankCheck { get; set; } //[cite: 10]

        [JsonProperty("discntinfo")]
        [JsonPropertyName("discntinfo")]
        public DiscntInfo discntInfo { get; set; } //[cite: 10]

        [StringLength(235, MinimumLength = 1)]
        [JsonProperty("memoList")]
        [JsonPropertyName("memoList")]
        public string memoList { get; set; } //[cite: 10]
    }

    public class QryCheckBaseInfo
    {
        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("checkNo")]
        public string checkNo { get; set; } //[cite: 10]

        [Required]
        [StringLength(8, MinimumLength = 8)]
        [JsonProperty("checkD")]
        public string checkD { get; set; } //[cite: 10]

        [Required]
        [StringLength(2, MinimumLength = 2)]
        [JsonProperty("checkType")]
        public string checkType { get; set; } //[cite: 10]

        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("payingBkCod")]
        public string payingBkCod { get; set; } //[cite: 10]

        [Required]
        [StringLength(3, MinimumLength = 3)]
        [JsonProperty("currCod")]
        public string currCod { get; set; } //[cite: 10]

        [Required]
        [Range(1, 9999999999)]
        [JsonProperty("amt")]
        public long amt { get; set; } //[cite: 10]

        [Required]
        [StringLength(9, MinimumLength = 1)]
        [JsonProperty("drwrAcctNo")]
        public string drwrAcctNo { get; set; } //[cite: 10]

        [Required]
        [StringLength(1068, MinimumLength = 1)]
        [JsonProperty("drwrName")]
        public string drwrName { get; set; } //[cite: 10]

        [Required]
        [StringLength(5, MinimumLength = 5)]
        [JsonProperty("drwrPlace")]
        public string drwrPlace { get; set; } //[cite: 10]
    }

    public class QryPayeeInfo
    {
        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("payeeBkCod")]
        public string payeeBkCod { get; set; } //[cite: 10]

        [Required]
        [StringLength(16, MinimumLength = 16)]
        [JsonProperty("payeeAcctInfo")]
        public string payeeAcctInfo { get; set; } //[cite: 10]

        [Required]
        [StringLength(1068, MinimumLength = 1)]
        [JsonProperty("maskName")]
        public string maskName { get; set; } //[cite: 10]
    }

    public class ResCheckInfo
    {
        [Required]
        [JsonProperty("payeeOnly")]
        public bool payeeOnly { get; set; } = false; //[cite: 10]

        [Required]
        [StringLength(5, MinimumLength = 5)]
        [JsonProperty("payingPlace")]
        public string payingPlace { get; set; } //[cite: 10]

        [Required]
        [StringLength(80, MinimumLength = 1)]
        [JsonProperty("payingBkName")]
        public string payingBkName { get; set; } //[cite: 10]

        [Required]
        [StringLength(20, MinimumLength = 9)]
        [JsonProperty("payingBkTel")]
        public string payingBkTel { get; set; } //[cite: 10]

        [Required]
        [StringLength(/*10*/120, MinimumLength = 1)]
        [JsonProperty("checkStatus")]
        public string checkStatus { get; set; } //[cite: 10]
    }

    #endregion

    #region 4. 回應核心內容模型 (Response txType="02" 單一支票交易歷程查詢結果)

    public class CheckTxResult
    {
        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public TxCheckBaseInfo checkBaseInfo { get; set; } //[cite: 10]

        [Required]
        [JsonProperty("txList")]
        [JsonPropertyName("txList")]
        public List<TxListItem> txList { get; set; } //[cite: 10]

        [JsonProperty("endorsementList")]
        [JsonPropertyName("endorsementList")]
        public List<EndorsementHistory> endorsementList { get; set; } //[cite: 10]
    }

    public class TxCheckBaseInfo
    {
        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("checkNo")]
        public string checkNo { get; set; } //[cite: 10]

        [Required]
        [StringLength(8, MinimumLength = 8)]
        [JsonProperty("checkD")]
        public string checkD { get; set; } //[cite: 10]

        [Required]
        [StringLength(2, MinimumLength = 2)]
        [JsonProperty("checkType")]
        public string checkType { get; set; } //[cite: 10]

        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("payingBkCod")]
        public string payingBkCod { get; set; } //[cite: 10]

        [Required]
        [StringLength(3, MinimumLength = 3)]
        [JsonProperty("currCod")]
        public string currCod { get; set; } //[cite: 10]

        /// <summary> 金額，單位為元，依據PDF保持大寫 Amt </summary>
        [Required]
        [Range(1, 9999999999)]
        [JsonProperty("Amt")]
        [JsonPropertyName("Amt")]
        public long Amt { get; set; } //[cite: 10]

        [Required]
        [StringLength(9, MinimumLength = 1)]
        [JsonProperty("drwrAcctNo")]
        public string drwrAcctNo { get; set; } //[cite: 10]

        [Required]
        [StringLength(1068, MinimumLength = 1)]
        [JsonProperty("drwrName")]
        public string drwrName { get; set; } //[cite: 10]

        [Required]
        [StringLength(5, MinimumLength = 5)]
        [JsonProperty("drwrPlace")]
        public string drwrPlace { get; set; } //[cite: 10]

        [Required]
        [StringLength(/*10*/120, MinimumLength = 1)]
        [JsonProperty("checkStatus")]
        public string checkStatus { get; set; } //[cite: 10]
    }

    public class TxListItem
    {
        /// <summary>
        /// 交易項目代碼，定義如下： 
        ///"001"：簽發； 
        ///"002"：背書轉讓； 
        ///"003"：改存； 
        ///"005"：退回； 
        ///"006"：作廢； 
        ///"007"：融資註記；（僅限融資申請人可
        ///以看到） 
        ///"008"：取消融資註記；（僅限融資申請
        ///人可以看到） 
        ///"009"：撤銷付款委託；（僅限發票人可
        ///以看到） 
        ///"010"：取消撤銷付款委託；（僅限發票
        ///人可以看到） 
        ///"011"：當日提示/重行提示； 
        ///"012"：假處分退票； 
        ///"013"：撤銷假處分； 
        ///"019"：提示交換； 
        ///"021"：退票； 
        ///135 
        ///"022"：付訖； 
        ///"023"：利益償還查詢結果；（V4 新增，完整流程詳見 Phase 1） 
        /// </summary>
        [Required]
        [StringLength(3, MinimumLength = 3)]
        [JsonProperty("txTransType")]
        public string txTransType { get; set; } = "999"; //[cite: 10]

        [Required]
        [StringLength(8, MinimumLength = 8)]
        [JsonProperty("txDate")]
        public string txDate { get; set; } = "99999999"; //[cite: 10]

        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("issueBkCod")]
        public string issueBkCod { get; set; } = "999999999"; //[cite: 10]

        [Required]
        [StringLength(16, MinimumLength = 1)]
        [JsonProperty("issueAcctInfo")]
        public string issueAcctInfo { get; set; } = "9"; //[cite: 10]

        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("acceptBkCod")]
        public string acceptBkCod { get; set; } = "999999999"; //[cite: 10]

        [StringLength(16, MinimumLength = 1)]
        [JsonProperty("acceptAcctInfo")]
        public string acceptAcctInfo { get; set; } = "9"; //[cite: 10]

        [Required]
        [StringLength(2, MinimumLength = 2)]
        [JsonProperty("acceptNo")]
        public string acceptNo { get; set; } = "99"; //[cite: 10]

        [Required]
        [StringLength(1078, MinimumLength = 1)]
        [JsonProperty("acceptIdNo")]
        public string acceptIdNo { get; set; } = "9"; //[cite: 10]

        [StringLength(10, MinimumLength = 1)]
        [JsonProperty("issueTxResult")]
        public string issueTxResult { get; set; } = "9"; //[cite: 10]

        [StringLength(10, MinimumLength = 1)]
        [JsonProperty("acceptTxResult")]
        public string acceptTxResult { get; set; } = "9"; //[cite: 10]

        [StringLength(235, MinimumLength = 1)]
        [JsonProperty("memoList")]
        public string memoList { get; set; } = "9"; //[cite: 10]

        [StringLength(80, MinimumLength = 1)]
        [JsonProperty("comment")]
        public string comment { get; set; } = "9"; //[cite: 10]
    }

    public class EndorsementHistory
    {
        [Required]
        [StringLength(8, MinimumLength = 8)]
        [JsonProperty("trnsfDate")]
        public string trnsfDate { get; set; } //[cite: 10]

        [Required]
        [JsonProperty("endorserInfo")]
        public QryEndorserInfo endorserInfo { get; set; } //[cite: 10]

        [Required]
        [JsonProperty("endorseeInfo")]
        public QryEndorseeInfo endorseeInfo { get; set; } //[cite: 10]

        /// <summary>
        /// 這一筆背書當時，支票是否已被標記「禁止背書轉讓」(V4 Phase 0 第 6 項／Phase 3 R4，見
        /// NIECheckCommon.Models.ECheckModelsG.API2.EndorsementHistory.payeeOnly 的完整說明與
        /// 已知限制)。查詢申請 API 回應需要帶出這個值，才能讓銀行據此判斷禁止背書轉讓的責任歸屬。
        /// </summary>
        [Required]
        [JsonProperty("payeeOnly")]
        public bool payeeOnly { get; set; } = false;
    }

    public class QryEndorserInfo
    {
        [Required]
        [StringLength(1068, MinimumLength = 1)]
        [JsonProperty("endorserName")]
        public string endorserName { get; set; } //[cite: 10]

        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("endorserBank")]
        public string endorserBank { get; set; } //[cite: 10]

        [Required]
        [StringLength(16, MinimumLength = 16)]
        [JsonProperty("endorserAcct")]
        public string endorserAcct { get; set; } //[cite: 10]
    }

    public class QryEndorseeInfo
    {
        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("endorseeBkCod")]
        public string endorseeBkCod { get; set; } //[cite: 10]

        [Required]
        [StringLength(16, MinimumLength = 16)]
        [JsonProperty("endorseeAcctInfo")]
        public string endorseeAcctInfo { get; set; } //[cite: 10]

        [Required]
        [StringLength(1068, MinimumLength = 1)]
        [JsonProperty("maskName")]
        public string maskName { get; set; } //[cite: 10]

        [StringLength(100, MinimumLength = 1)]
        [JsonProperty("endorseeMemo")]
        public string endorseeMemo { get; set; } //[cite: 10]
    }

    #endregion

    #region 5. 共用子物件模型 (Bonds, BankCheck, DiscntInfo)

    public class Bonds
    {
        [Required]
        [StringLength(10, MinimumLength = 1)]
        [JsonProperty("tender")]
        public string tender { get; set; } //[cite: 10]

        [Required]
        [StringLength(8, MinimumLength = 1)]
        [JsonProperty("tenderingCode")]
        public string tenderingCode { get; set; } //[cite: 10]

        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("tenderingID")]
        public string tenderingID { get; set; } //[cite: 10]

        [Required]
        [StringLength(2)]
        [JsonProperty("tenderNo")]
        public string tenderNo { get; set; } //[cite: 10]

        [Required]
        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("bidders")]
        public string bidders { get; set; } //[cite: 10]

        [Required]
        [StringLength(80)]
        [JsonProperty("biddersName")]
        public string biddersName { get; set; } //[cite: 10]

        [Required]
        [StringLength(16)]
        [JsonProperty("biddersAccount")]
        public string biddersAccount { get; set; } //[cite: 10]

        [Required]
        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("applicationID")]
        public string applicationID { get; set; } //[cite: 10]

        [Required]
        [StringLength(1068)]
        [JsonProperty("applicationName")]
        public string applicationName { get; set; } //[cite: 10]
    }

    public class BankCheck
    {
        [Required]
        [StringLength(1068)]
        [JsonProperty("applicationName")]
        public string applicationName { get; set; } //[cite: 10]

        [Required]
        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("applicationID")]
        public string applicationID { get; set; } //[cite: 10]

        [Required]
        [StringLength(2, MinimumLength = 2)]
        [JsonProperty("applicationPurpCod")]
        public string applicationPurpCod { get; set; } //[cite: 10]

        [Required]
        [StringLength(200)]
        [JsonProperty("applicationPurpDesc")]
        public string applicationPurpDesc { get; set; } //[cite: 10]
    }

    public class DiscntInfo
    {
        [Required]
        [StringLength(9, MinimumLength = 9)]
        [JsonProperty("discntBkCod")]
        public string discntBkCod { get; set; } //[cite: 10]

        [Required]
        [StringLength(16, MinimumLength = 16)]
        [JsonProperty("discntAcctNo")]
        public string discntAcctNo { get; set; } //[cite: 10]

        [Required]
        [StringLength(10, MinimumLength = 8)]
        [JsonProperty("discntID")]
        public string discntID { get; set; } //[cite: 10]
    }

    #endregion
}