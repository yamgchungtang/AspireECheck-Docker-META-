using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace ECheck.Models.API05
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 申請訊息通知 API 請求訊息外層[cite: 8]
    /// URL: https://{銀行 host}/ECHECK_API/V1/msg/msgECheck[cite: 8]
    /// HTTP Method: POST[cite: 8]
    /// </summary>
    public class MsgECheckRequest
    {
        /// <summary> 電子支票平台代號，固定為 "9990000" </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } = "9990000"; //[cite: 8]

        /// <summary> 接收此API(被通知銀行)的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } //[cite: 8]

        /// <summary> 系統交易識別碼，由電子支票平台編列 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } //[cite: 8]

        /// <summary> 交易日期時間，格式：yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } //[cite: 8]

        /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "重送交易註記")]
        [JsonProperty("flagType")]
        [JsonPropertyName("flagType")]
        public bool flagType { get; set; } = false; //[cite: 8]

        /// <summary>
        /// 交易型態 (01:作廢, 02:撤銷付款委託, 03:取消撤銷付款委託, 04:假處份退票, 05:撤銷假處份, 
        /// 06:交易結果通知, 10:本所代為操作重行提示, 11:本所代為操作退回, 12:本所代為操作作廢,
        /// 13:本所代為操作變更提示日/暫不停示, 14:本所代為操作融資註記, 15:本所代為操作取消融資註記,
        /// 16:本所代為操作假處分退票, 17:本所代為操作撤銷假處分)
        /// </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(0[1-6]|1[0-7])$", ErrorMessage = "{0}必須為規格定義之代碼")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } //[cite: 8]

        /// <summary> 對帳日期，應與原「電子支票申請作業」API的對帳日期一致，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } //[cite: 8]

        /// <summary> API交易明細資料內容區塊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } //[cite: 8]
    }
    public class MsgECheckRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {

        /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "重送交易註記")]
        [JsonProperty("flagType")]
        [JsonPropertyName("flagType")]
        public bool flagType { get; set; } = false; //[cite: 8]

        /// <summary>
        /// 交易型態 (01:作廢, 02:撤銷付款委託, 03:取消撤銷付款委託, 04:假處份退票, 05:撤銷假處份, 
        /// 06:交易結果通知, 07:利益償還通知（給提示行，V4 新增）, 10:本所代為操作重行提示, 11:本所代為操作退回, 12:本所代為操作作廢,
        /// 13:本所代為操作變更提示日/暫不停示, 14:本所代為操作融資註記, 15:本所代為操作取消融資註記,
        /// 16:本所代為操作假處分退票, 17:本所代為操作撤銷假處分, 18:本所代為操作利益償還（給付款行，V4 新增，完整流程詳見 Phase 1）)
        /// </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(0[1-7]|1[0-8])$", ErrorMessage = "{0}必須為規格定義之代碼")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } = default!;

        /// <summary> 對帳日期，應與原「電子支票申請作業」API的對帳日期一致，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } //[cite: 8]
    }


   
    /// <summary>
    /// 申請訊息通知 API 回應訊息格式[cite: 8]
    /// </summary>
    public class MsgECheckResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        ///// <summary> 同請求訊息的發送行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } //[cite: 8]

        ///// <summary> 同請求訊息的目的行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } //[cite: 8]

        ///// <summary> 同請求訊息的系統交易編號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } //[cite: 8]

        ///// <summary> 同請求訊息的交易日期時間 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } //[cite: 8]

        ///// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } //[cite: 8]

        ///// <summary> 回應代碼的中文訊息說明 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } //[cite: 8]
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    /// <summary>
    /// JSON 格式交易資料內容 (申請訊息通知專用)[cite: 8]
    /// </summary>
    public class TransData
    {
        /// <summary> 電子支票交易中無需簽章與加密欄位 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public UserUnsignedData userUnsignedData { get; set; } //[cite: 8]
    }

    #endregion

    #region 3. 非簽章常規檢核區塊模型 (UserUnsignedData)

    /// <summary>
    /// 電子支票交易中無需簽章與加密之內容[cite: 8]
    /// </summary>
    public class UserUnsignedData
    {
        /// <summary> 作廢與交易結果通知之原交易識別資訊 (txType="01"、"06"為必要) </summary>
        [Display(Name = "原交易識別資訊")]
        [JsonProperty("orgTxInfo")]
        [JsonPropertyName("orgTxInfo")]
        public OrgTxInfo orgTxInfo { get; set; } = null!;

        /// <summary> 電子支票基本資訊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "電子支票基本資訊")]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; }

        /// <summary> 欲提示日期，如暫不提示則為"99999999" (txType="13"為必要) </summary>
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "欲提示日期")]
        [JsonProperty("prsnClrgD")]
        [JsonPropertyName("prsnClrgD")]
        public string prsnClrgD { get; set; } = null!;

        /// <summary> 押標金返還資料 (V4 升級清單指出改為 txType="11" 時為必要；原規格為 txType="01" 且為退回押標金之交易時為必要；V4 改版紀錄未列此異動，採用 V4 清單之說法，但待向票交所確認後再實際調整驗證邏輯) </summary>
        [Display(Name = "押標金返還資料")]
        [JsonProperty("refundInfo")]
        [JsonPropertyName("refundInfo")]
        public RefundInfo refundInfo { get; set; } = null!;

        /// <summary> 融資資訊區塊 (txType="14" 本所代為操作融資註記為必要) </summary>
        [Display(Name = "融資資訊")]
        [JsonProperty("discntInfo")]
        [JsonPropertyName("discntInfo")]
        public DiscntInfo discntInfo { get; set; } = null!;

        /// <summary> 執票人提示行與帳號資訊 (txType="07"、"18" 利益償還通知時為必要；完整流程詳見 Phase 1) </summary>
        [Display(Name = "執票人提示行與帳號資訊")]
        [JsonProperty("payeeInfo")]
        [JsonPropertyName("payeeInfo")]
        public PayeeInfo payeeInfo { get; set; } = null!;

        /// <summary> 交易結果 (通知此筆電子支票的最終處理結果) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(20, MinimumLength = 1)]
        [Display(Name = "交易結果")]
        [JsonProperty("txResult")]
        [JsonPropertyName("txResult")]
        public string txResult { get; set; } = null!;

        /// <summary> 補充記載資訊 (txType="04", "05", "16", "17" 假處份相關交易為必要) </summary>
        [StringLength(235, MinimumLength = 1)]
        [Display(Name = "補充記載資訊")]
        [JsonProperty("memoList")]
        [JsonPropertyName("memoList")]
        public string memoList { get; set; } = null!;

        /// <summary> 附言欄，無資料時可省略 </summary>
        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string comment { get; set; } = null!;
    }

    /// <summary>
    /// 執票人提示行與帳號資訊 (msgECheck txType="07"、"18" 利益償還通知專用，V4 新增，完整流程詳見 Phase 1)[cite: 8]
    /// </summary>
    public class PayeeInfo
    {
        /// <summary> 提示行代號 (9 碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "{0}固定為 9 碼")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "提示行代號")]
        [JsonProperty("payeeBkCod")]
        [JsonPropertyName("payeeBkCod")]
        public string payeeBkCod { get; set; } //[cite: 8]

        /// <summary> 執票人帳號，右靠左補 0，需填滿 16 位 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "{0}固定為 16 碼")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "{0}必須為 16 碼數字")]
        [Display(Name = "執票人帳號")]
        [JsonProperty("payeeAcctInfo")]
        [JsonPropertyName("payeeAcctInfo")]
        public string payeeAcctInfo { get; set; } //[cite: 8]
    }

    /// <summary>
    /// 原交易識別資訊[cite: 8]
    /// </summary>
    public class OrgTxInfo
    {
        /// <summary> 原交易的發動銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [Display(Name = "原交易發動行代號")]
        [JsonProperty("orgSourceID")]
        [JsonPropertyName("orgSourceID")]
        public string orgSourceID { get; set; } //[cite: 8]

        /// <summary> 原交易的系統交易編號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [Display(Name = "原交易系統交易編號")]
        [JsonProperty("orgSeqNo")]
        [JsonPropertyName("orgSeqNo")]
        public string orgSeqNo { get; set; } //[cite: 8]

        /// <summary> 原交易的交易日期時間 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [Display(Name = "原交易日期時間")]
        [JsonProperty("orgTxDateTime")]
        [JsonPropertyName("orgTxDateTime")]
        public string orgTxDateTime { get; set; } //[cite: 8]
    }

    /// <summary>
    /// 電子支票基本資訊共用結構[cite: 8]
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
        public string checkNo { get; set; } //[cite: 8]

        /// <summary> 支票票載發票日，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}必須為 8 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; } //[cite: 8]

        /// <summary> 幣別代號，固定使用 "TWD" 台幣 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression(@"^TWD$", ErrorMessage = "{0}固定使用 'TWD'")]
        [Display(Name = "幣別代號")]
        [JsonProperty("currCod")]
        [JsonPropertyName("currCod")]
        public string currCod { get; set; } = "TWD"; //[cite: 8]

        /// <summary> 支票金額 (整數，單位：元) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Range(1, 9999999999, ErrorMessage = "{0}金額超出範圍")]
        [Display(Name = "金額")]
        [JsonProperty("amt")]
        [JsonPropertyName("amt")]
        public long amt { get; set; } //[cite: 8]

        /// <summary> 支票種類 (61:電子支票, 62:電子本行支票) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(61|62)$", ErrorMessage = "{0}必須為 '61' 或 '62'")]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; } //[cite: 8]

        /// <summary> 付款行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; } //[cite: 8]

        /// <summary> 發票人於付款行開立之支票存款帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [RegularExpression(@"^\d{1,9}$")]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; } //[cite: 8]
    }

    /// <summary>
    /// 押標金返還資料[cite: 8]
    /// </summary>
    public class RefundInfo
    {
        /// <summary> 是否返還票面金額 (true: 返還票面金額) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "是否返還金額")]
        [JsonProperty("reFund")]
        [JsonPropertyName("reFund")]
        public bool reFund { get; set; } //[cite: 8]

        /// <summary> 投標廠商統一編號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "投標廠商統一編號")]
        [JsonProperty("bidders")]
        [JsonPropertyName("bidders")]
        public string bidders { get; set; } //[cite: 8]

        /// <summary> 投標廠商名稱 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "投標廠商名稱")]
        [JsonProperty("biddersName")]
        [JsonPropertyName("biddersName")]
        public string biddersName { get; set; } //[cite: 8]

        /// <summary> 投標廠商入帳帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [Display(Name = "投標廠商入帳帳號")]
        [JsonProperty("biddersAccount")]
        [JsonPropertyName("biddersAccount")]
        public string biddersAccount { get; set; } //[cite: 8]
    }

    /// <summary>
    /// 融資資訊物件 (txType="14" 本所代為操作融資註記為必要)[cite: 8]
    /// </summary>
    public class DiscntInfo
    {
        /// <summary> 融資銀行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "融資銀行代號")]
        [JsonProperty("discntBkCod")]
        [JsonPropertyName("discntBkCod")]
        public string discntBkCod { get; set; } //[cite: 8]

        /// <summary> 融資備償專戶帳號，右靠左補0填滿16位 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "融資備償專戶帳號")]
        [JsonProperty("discntAcctNo")]
        [JsonPropertyName("discntAcctNo")]
        public string discntAcctNo { get; set; } //[cite: 8]

        /// <summary> 融資申請人身分證字號或統編 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "融資申請人ID")]
        [JsonProperty("discntID")]
        [JsonPropertyName("discntID")]
        public string discntID { get; set; } //[cite: 8]
    }

    #endregion
}