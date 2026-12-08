using AutoMapper;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json.Serialization;
using Map = NIECheckCommon.Models.ECheckModelsG;

namespace ECheck.Models.API01
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 簽發申請/背書轉讓/改存 API 請求訊息外層 [cite: 6, 71]
    /// URL: https://{echeck-host}/ECHECK_API/V1/transfer/depECheck [cite: 81]
    /// HTTP Method: POST [cite: 82]
    /// </summary>
    public class ECheckTransferRequest_NOUSE : NIECheckCommon.Models.ECheckModelsG.Request
    {
        ///// <summary> 發送此API的銀行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        //[RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } // [cite: 96, 98, 100]

        ///// <summary> 電子支票平台代號，固定為 "9990000" </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        //[RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } // [cite: 102, 103, 105]

        ///// <summary> 系統交易編號，7碼數字，同一交易日不可重複 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        //[RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } // [cite: 107, 109, 111, 119]

        ///// <summary> 交易日期時間，格式：yyyyMMddHHmmss </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        //[RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } // [cite: 112, 114, 121]

        /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "重送交易註記")]
        [JsonProperty("flagType")]
        [JsonPropertyName("flagType")]
        public bool flagType { get; set; } = false; // [cite: 116, 122, 123, 124]

        /// <summary> 交易型態 (01:簽發支票, 02:背書轉讓, 03:改存) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(01|02|03)$", ErrorMessage = "{0}必須為 01:簽發支票, 02:背書轉讓, 03:改存")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } = null!;

        /// <summary> API交易明細資料內容區塊 </summary>
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        //public TransData TransData { get; set; } 
        public NIECheckCommon.Models.ECheckModelsG.TransData<UserUnsignedData> TransData { get; set; }
    }

    public class ECheckTransferRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
            /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
            [Display(Name = "重送交易註記")]
            [JsonProperty("flagType")]
            [JsonPropertyName("flagType")]
            public bool flagType { get; set; } = false;

            /// <summary> 交易型態(01:簽發支票, 02:背書轉讓, 03:改存) </summary>
            [Required(ErrorMessage = "{0}為必要欄位")]
            [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
            [RegularExpression(@"^(01|02|03)$", ErrorMessage = "{0}必須為 01:簽發支票, 02:背書轉讓, 03:改存")]
            [Display(Name = "交易型態")]
            [JsonProperty("txType")]
            [JsonPropertyName("txType")]
            public string txType { get; set; }

            public ECheck.Models.API07.TxListItem? ToTxListItem(ECheckTransferRequest<UserUnsignedData> request, IMapper mapper)
            {
                // BUGFIX: this used to be "new ECheck.Models.API07.TxListItem()" (the base class).
                // checkNo/checkD/checkType/payingBkCod/drwrAcctNo are NOT NULL columns on the TxListItem
                // DB table (see rev78's CreateTable), but those 5 properties only exist on CheckInfoTrace
                // (the derived class) - the base ECheck.Models.API07.TxListItem this method used to build
                // doesn't declare them at all, so they could never be set here no matter what. The old
                // comment on this method claimed "every one of TxListItem's [Required] properties is
                // explicitly set below anyway" - that was true only for the base class's own properties
                // (txTransType/txDate/issueBkCod/issueAcctInfo/acceptBkCod/acceptAcctInfo/acceptNo/
                // acceptIdNo); checkNo/checkD/checkType/payingBkCod/drwrAcctNo were silently never
                // populated by any caller, and SaveChangesAsync only surfaced that as
                // "無法插入 NULL 值到資料行 'checkD'"/'checkNo'/'checkType'/'payingBkCod'/'drwrAcctNo'
                // whenever a code path actually reached the save (previously masked by the earlier
                // acceptTxResult/HandleMessageAsync bugs before those were fixed). Constructing a
                // CheckInfoTrace here instead (upcast to the base return type - CheckInfoTrace IS-A
                // ECheck.Models.API07.TxListItem) means the object AutoMapper.Map<CheckInfoTrace>(...)
                // builds from in every caller actually carries these 5 fields, so they can be set below
                // instead of being structurally impossible to set.
                CheckInfoTrace txListItem = new CheckInfoTrace();
                try
                {
                    switch (request.txType)
                    {
                        case "01":
                            {
                                var VV = request.TransData.ToCheckBaseInfoForUserSigned(mapper);
                                // txListItem is already the fresh instance from the top of this method -
                                // NOT re-assigned via mapper.Map<TxListItem>(VV) here. TxListItem
                                // (txTransType/txDate/issueBkCod/issueAcctInfo/acceptBkCod/acceptAcctInfo/
                                // acceptNo/acceptIdNo/...) shares no field names at all with
                                // CheckBaseInfoForUserSigned (checkNo/checkD/currCod/amt/checkType/
                                // payingBkCod/drwrAcctNo) - those 5 are copied explicitly below instead,
                                // straight onto the CheckInfoTrace-typed txListItem (see the BUGFIX comment
                                // above this method for why that requires txListItem to be a CheckInfoTrace,
                                // not the base TxListItem). No CreateMap<CheckBaseInfoForUserSigned,
                                // TxListItem> was ever configured, so a mapper.Map<TxListItem>(VV) call
                                // would always throw AutoMapperMappingException - silently caught by this
                                // method's catch block below and turned into a null return - which every
                                // caller (checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.
                                // ToTxListItem(...)); checkInfoTrace.issueTxResult = ...) then dereferenced
                                // without a null-check, producing a confusing NullReferenceException two
                                // hops away from the real cause.

                                txListItem.txTransType = request.txType;
                                txListItem.txDate = this.txDateTime.Substring(0, 8);

                                txListItem.issueBkCod = VV.payingBkCod;
                                txListItem.issueAcctInfo = VV.drwrAcctNo;
                                var userSignedInfo = request.TransData.ToUserSignedInfo(mapper);
                                txListItem.acceptBkCod = userSignedInfo.signedPayload.payeeInfo.payeeBkCod;
                                txListItem.acceptAcctInfo = userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo;
                                txListItem.acceptNo = userSignedInfo.signedPayload.payeeInfo.payeeNo;
                                txListItem.acceptIdNo = userSignedInfo.signedPayload.payeeInfo.payeeIdNo;
                                txListItem.checkNo = VV.checkNo;
                                txListItem.checkD = VV.checkD;
                                txListItem.checkType = VV.checkType;
                                txListItem.payingBkCod = VV.payingBkCod;
                                txListItem.drwrAcctNo = VV.drwrAcctNo;
                        }
                        break;
                        case "02":
                            {
                                var VV = request.TransData.ToCheckBaseInfoForEndorser(mapper);
                                // See the case "01" comment above - same reasoning applies here.

                                txListItem.txTransType = request.txType;
                                txListItem.txDate = this.txDateTime.Substring(0, 8);

                                var endorserSignedInfo = request.TransData.ToEndorseSignedInfo(mapper);
                                txListItem.issueBkCod = endorserSignedInfo.signedPayload.endorserInfo.endorserBank;
                                txListItem.issueAcctInfo = endorserSignedInfo.signedPayload.endorserInfo.endorserAcct;
                                txListItem.acceptBkCod = endorserSignedInfo.signedPayload.endorseeInfo.endorseeBkCod;
                                txListItem.acceptAcctInfo = endorserSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo;
                                txListItem.acceptNo = endorserSignedInfo.signedPayload.endorseeInfo.endorseeNo;
                                txListItem.acceptIdNo = endorserSignedInfo.signedPayload.endorseeInfo.endorseeIdNo;
                                txListItem.checkNo = VV.checkNo;
                                txListItem.checkD = VV.checkD;
                                txListItem.checkType = VV.checkType;
                                txListItem.payingBkCod = VV.payingBkCod;
                                txListItem.drwrAcctNo = VV.drwrAcctNo;
                            }
                   
                            break;
                        case "03":
                            {
                                var VV = request.TransData.ToCheckBaseInfoForDeposit(mapper);
                                // See the case "01" comment above - same reasoning applies here.

                                txListItem.txTransType = request.txType;
                                txListItem.txDate = this.txDateTime.Substring(0, 8);

                                txListItem.issueBkCod = VV.payingBkCod;

                                txListItem.issueAcctInfo = VV.drwrAcctNo;
                                var depositCheckInfo = request.TransData.depositCheckInfo;
                                txListItem.acceptBkCod = depositCheckInfo.holderinfo.holderBkCod;
                                txListItem.acceptAcctInfo = depositCheckInfo.holderinfo.holderAcctInfo;
                                txListItem.acceptNo = depositCheckInfo.holderinfo.holderNo;
                                txListItem.acceptIdNo = depositCheckInfo.holderinfo.holderName;
                                txListItem.checkNo = VV.checkNo;
                                txListItem.checkD = VV.checkD;
                                txListItem.checkType = VV.checkType;
                                txListItem.payingBkCod = VV.payingBkCod;
                                txListItem.drwrAcctNo = VV.drwrAcctNo;
                            }
                            break;
                    }

                    // memoList/comment are also NOT NULL columns on TxListItem (nvarchar(235)/nvarchar(80))
                    // that nothing above ever populates - same optional-but-NOT-NULL landmine already fixed
                    // for UserUnsignedData.memoList/comment elsewhere in this codebase. Defaulting here too,
                    // before it has a chance to surface as yet another masked DbUpdateException.
                    txListItem.memoList ??= " ";
                    txListItem.comment ??= " ";

                    return txListItem;
                }
                catch (Exception ex)
                {
                    // Previously: silently returned null here. Every one of this method's callers (all 11
                    // call sites across OutGoingController/InGoingController/IssueController) does
                    // "checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(...));
                    // checkInfoTrace.issueTxResult = ...;" with no null-check - Map<T>(null) returns null,
                    // so a swallowed exception here always surfaced as a NullReferenceException on the very
                    // next line instead, two hops away from whatever actually failed inside this method.
                    // Rethrowing (wrapped, so the original exception/stack trace is preserved as
                    // InnerException) lets that get reported accurately instead.
                    throw new InvalidOperationException($"ToTxListItem 失敗 (txType={request?.txType}): {ex.Message}", ex);
                }
            }
    }
        /// <summary>
    /// 簽發申請/背書轉讓/改存 API 回應訊息格式 [cite: 217]
    /// </summary>
    public class ECheckTransferResponse: NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        ///// <summary> 同請求訊息的發送行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } // [cite: 242, 244, 246]

        ///// <summary> 同請求訊息的目的行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } // [cite: 247, 249, 251]

        ///// <summary> 同請求訊息的系統交易編號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } // [cite: 252, 254, 256]

        ///// <summary> 同請求訊息的交易日期時間 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } // [cite: 257, 259, 262]

        ///// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } // [cite: 263, 265, 267, 303]

        ///// <summary> 回應代碼的中文訊息說明 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } // [cite: 268, 270, 276]

        /// <summary> 報表對帳營業日期，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } // [cite: 272, 274, 277]

        /// <summary> 交易成功後的支票狀態 (如：簽發、背書轉讓、改存) </summary>
        [StringLength(20)]
        [Display(Name = "支票狀態")]
        [JsonProperty("checkStatus")]
        [JsonPropertyName("checkStatus")]
        public string checkStatus { get; set; } // [cite: 279, 280, 283]
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    /// <summary>
    /// JSON 格式交易資料內容 [cite: 143]
    /// </summary>:
    public class TransData_NOUSE : Map.TransData<UserUnsignedData>
    {
        /// <summary> 發票人對電子支票的簽章 (txType='01'時必要，PKCS#7 Base64格式) </summary>
        [Display(Name = "發票人對電子支票的簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string userSignedSignature { get; set; } // [cite: 144]

        /// <summary> 背書人對電子支票的簽章 (txType='02'時必要，PKCS#7 Base64格式) </summary>
        [Display(Name = "背書人對電子支票的簽章")]
        [JsonProperty("endorserSignedSignature")]
        [JsonPropertyName("endorserSignedSignature")]
        public string endorserSignedSignature { get; set; } // [cite: 144]

        /// <summary> 改存電子支票資訊區塊 (txType='03'時必要) </summary>
        [Display(Name = "改存電子支票資訊")]
        [JsonProperty("depositCheckInfo")]
        [JsonPropertyName("depositCheckInfo")]
        public DepositCheckInfo depositCheckInfo { get; set; } // [cite: 144]

        /// <summary> 交易中無需簽章與加密之常規檢核欄位 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[Display(Name = "無需簽章與加密欄位")]
        //[JsonProperty("userUnsignedData")]
        //[JsonPropertyName("userUnsignedData")]
        //public UserUnsignedData userUnsignedData { get; set; } // [cite: 144]
    }

    /// <summary>
    /// 電子支票基本資訊共用結構 [cite: 154, 167, 186]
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
        public string checkNo { get; set; } // [cite: 154, 167, 186]

        /// <summary> 支票票載發票日，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}必須為 8 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; } // [cite: 154, 167, 186]

        /// <summary> 幣別代號，固定使用 "TWD" 台幣 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression(@"^TWD$", ErrorMessage = "{0}固定使用 'TWD'")]
        [Display(Name = "幣別代號")]
        [JsonProperty("currCod")]
        [JsonPropertyName("currCod")]
        public string currCod { get; set; } = "TWD"; // [cite: 154, 167, 186]

        /// <summary> 支票金額 (整數，單位：元) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Range(1, 9999999999, ErrorMessage = "{0}金額超出範圍")]
        [Display(Name = "金額")]
        [JsonProperty("amt")]
        [JsonPropertyName("amt")]
        public long amt { get; set; } // [cite: 154, 167, 186]

        /// <summary> 支票種類 (61:電子支票, 62:電子本行支票) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(61|62)$", ErrorMessage = "{0}必須為 '61' 或 '62'")]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; } // [cite: 154, 167, 186]

        /// <summary> 付款行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; } // [cite: 154, 167, 186]

        /// <summary> 發票人於付款行開立之支票存款帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [RegularExpression(@"^\d{1,9}$")]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; } // [cite: 154, 175, 197]
    }

    #endregion

    #region 3. Payload 內部定義模型 (簽發、背書與改存)

    // --- 3.1 發票人簽章內部區塊 (userSignedSignature Payload) ---
    /// <summary> 發票人支票簽章封包內的原始資料內容結構 </summary>
    public class UserSignedSignaturePayload
    {
        /// <summary> 電子支票基本資訊 </summary>
        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } // [cite: 154]

        /// <summary> 執票人(收款人)之帳戶及身分識別資訊 </summary>
        [Required]
        [JsonProperty("payeeInfo")]
        [JsonPropertyName("payeeInfo")]
        public PayeeInfo payeeInfo { get; set; } // [cite: 154]
    }

    /// <summary> 執票人(收款人)帳戶與身分明細資料 </summary>
    public class PayeeInfo
    {
        /// <summary> 提示行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$")]
        [Display(Name = "提示行代號")]
        [JsonProperty("payeeBkCod")]
        [JsonPropertyName("payeeBkCod")]
        public string payeeBkCod { get; set; } // [cite: 154]

        /// <summary> 執票人之銀行往來帳號 (右靠左補0，需填滿16位) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "執票人帳號")]
        [JsonProperty("payeeAcctInfo")]
        [JsonPropertyName("payeeAcctInfo")]
        public string payeeAcctInfo { get; set; } // [cite: 154]

        /// <summary> v2:執票人身分識別代碼 (01:企業戶統編, 02:手機, 03:戶名, 04:統編末4碼) 
        /// v4:執票人身分識別代碼:"01":企業戶統編"02":個人戶手機號碼"03":個人戶戶名"04":個人戶統編末 4 碼"05":個人戶統編 10 碼+完整戶名"06":企業戶統編 8 碼+完整商號戶名
        //</summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(01|02|03|04)$")]
        [Display(Name = "執票人身分識別代碼")]
        [JsonProperty("payeeNo")]
        [JsonPropertyName("payeeNo")]
        public string payeeNo { get; set; } // [cite: 154, 162]

        /// <summary> 執票人身份資訊，依據「身分識別代碼」可以是：企業戶：統一編號個人戶：手機號碼/戶名/統編末 4 碼三擇 1改存交易:人戶統編 10 碼+完整戶名 企業戶統編 8 碼+完整商號戶名 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對，採用 CNS11643 編碼後，再以 Base64 進行編碼。</summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "執票人身份資訊")]
        [JsonProperty("payeeIdNo")]
        [JsonPropertyName("payeeIdNo")]
        public string payeeIdNo { get; set; } // [cite: 162]
    }


    // --- 3.2 背書人簽章內部區塊 (endorserSignedSignature Payload) ---
    /// <summary> 背書人支票背書轉讓簽章封包內的原始資料結構 </summary>
    public class EndorserSignedSignaturePayload
    {
        /// <summary> 電子支票基本資訊 </summary>
        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } // [cite: 167]

        /// <summary> 轉讓發動方（背書人）的帳戶與姓名資訊 </summary>
        [Required]
        [JsonProperty("endorserInfo")]
        [JsonPropertyName("endorserInfo")]
        public EndorserInfo endorserInfo { get; set; } // [cite: 175]

        /// <summary> 轉讓收受方（被背書人）的帳戶與識別資訊 </summary>
        [Required]
        [JsonProperty("endorseeInfo")]
        [JsonPropertyName("endorseeInfo")]
        public EndorseeInfo endorseeInfo { get; set; } // [cite: 175]

        /// <summary> 發票人或前手背書轉讓人的原始簽章值 (Base64編碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "前手簽章值")]
        [JsonProperty("exUserSignValue")]
        [JsonPropertyName("exUserSignValue")]
        public string exUserSignValue { get; set; } // [cite: 183]
    }

    /// <summary> 背書轉讓發動方(背書人)資訊 </summary>
    public class EndorserInfo
    {
        /// <summary> 背書人戶名 (遮罩姓名或完整商號，採CNS11643與Base64編碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "背書人戶名")]
        [JsonProperty("endorserName")]
        [JsonPropertyName("endorserName")]
        public string endorserName { get; set; } // [cite: 175]

        /// <summary> 背書人往來銀行代號 (9碼組態) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$")]
        [Display(Name = "背書人銀行代號")]
        [JsonProperty("endorserBank")]
        [JsonPropertyName("endorserBank")]
        public string endorserBank { get; set; } // [cite: 175]

        /// <summary> 背書人之銀行往來帳號 (右靠左補0，需填滿16位) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "背書人往來帳號")]
        [JsonProperty("endorserAcctInfo")]
        [JsonPropertyName("endorserAcctInfo")]
        public string endorserAcctInfo { get; set; } // [cite: 175]

        /// <summary> 票據背書轉讓日期，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$")]
        [Display(Name = "轉讓日期")]
        [JsonProperty("trnsfDate")]
        [JsonPropertyName("trnsfDate")]
        public string trnsfDate { get; set; } // [cite: 175]
    }

    /// <summary> 背書轉讓收受方(被背書人)資訊 </summary>
    public class EndorseeInfo
    {
        /// <summary> 被背書人提示往來銀行代號 (9碼組態) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "被背書人銀行代號")]
        [JsonProperty("endorseeBkCod")]
        [JsonPropertyName("endorseeBkCod")]
        public string endorseeBkCod { get; set; } // [cite: 175]

        /// <summary> 被背書人往來帳號 (右靠左補0，填滿16位) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [Display(Name = "被背書人帳號")]
        [JsonProperty("endorseeAcctInfo")]
        [JsonPropertyName("endorseeAcctInfo")]
        public string endorseeAcctInfo { get; set; } // [cite: 175]

        /// <summary> 被背書人身分識別代碼 (01:企業統編, 02:手機, 03:戶名, 04:統編末4碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(01|02|03|04)$")]
        [Display(Name = "被背書人身分識別代碼")]
        [JsonProperty("endorseeNo")]
        [JsonPropertyName("endorseeNo")]
        public string endorseeNo { get; set; } // [cite: 175]

        /// <summary> 被背書人身分明細資料 (依識別代碼填寫，中文需經CNS及Base64編碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "被背書人身份資訊")]
        [JsonProperty("endorseeIdNo")]
        [JsonPropertyName("endorseeIdNo")]
        public string endorseeIdNo { get; set; } // [cite: 175, 183]
    }


    // --- 3.3 改存電子支票資訊 (depositCheckInfo) ---
    /// <summary> 改存交易明細內容結構 (無需簽章) [cite: 185] </summary>
    public class DepositCheckInfo
    {
        /// <summary> 電子支票基本資訊 </summary>
        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } // [cite: 186]

        /// <summary> 改存後的執票人同名帳戶相關資訊 </summary>
        [Display(Name = "改存後執票人資訊")]
        [JsonProperty("holderinfo")]
        [JsonPropertyName("holderinfo")]
        public HolderInfo holderinfo { get; set; } // [cite: 197]
    }

    /// <summary> 改存交易之執票人帳戶明細資料 </summary>
    public class HolderInfo
    {
        /// <summary> 改存交易執票人之完整帳號戶名 (採CNS11643與Base64編碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "改存執票人完整戶名")]
        [JsonProperty("holderName")]
        [JsonPropertyName("holderName")]
        public string holderName { get; set; } // [cite: 197]

        /// <summary> 改存交易執票人統一編號或身分證字號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [RegularExpression(@"^[A-Z]\d{9}$|^\d{8}$", ErrorMessage = "{0}必須為身分證字號或企業統編")]
        [Display(Name = "改存執票人身分證或統編")]
        [JsonProperty("holderNo")]
        [JsonPropertyName("holderNo")]
        public string holderNo { get; set; } // [cite: 197]

        /// <summary> 改存收受之目的銀行代號 (9碼組態) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "改存交易銀行代號")]
        [JsonProperty("holderBkCod")]
        [JsonPropertyName("holderBkCod")]
        public string holderBkCod { get; set; } // [cite: 197]

        /// <summary> 改存收受之同主體轉入帳號 (右靠左補0，填滿16位) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "改存交易執票人帳號")]
        [JsonProperty("holderAcctInfo")]
        [JsonPropertyName("holderAcctInfo")]
        public string holderAcctInfo { get; set; } // [cite: 197]
    }

    #endregion

    #region 4. 非簽章常規檢核區塊模型 (UserUnsignedData)

    /// <summary> 交易中免簽章部分之常規支票內容外層 </summary>
    public class UserUnsignedData
    {
        /// <summary> 支票詳細規格資料項目 </summary>
        [Required]
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public CheckInfo checkInfo { get; set; } // [cite: 200]


        /// <summary> 政府採購網押標金用途專屬資料 </summary>
        [JsonProperty("bonds")]
        [JsonPropertyName("bonds")]
        public Bonds? bonds { get; set; } //[cite: 5]

        /// <summary> 執票人所需之對帳及銷帳單據資料陣列 </summary>
        [JsonProperty("proofs")]
        [JsonPropertyName("proofs")]
        public List<Proof>? proofs { get; set; } //[cite: 5]

        /// <summary> 一般用途本行支票(checkType='62')跨機構平台專用資訊 </summary>
        [JsonProperty("bankCheck")]
        [JsonPropertyName("bankCheck")]
        public BankCheck? bankCheck { get; set; } //[cite: 5]

        // V4 new field (non-required, reserved): ticket exchange plans to provide a test
        // environment by 2027-06-30 - can be developed now, wired up to real validation later.
        // Same shape as the existing memoList on API2/4/5/7.cs (StringLength 1..235, not
        // [Required]) - MapEx.UserUnsignedData already has this column (inherited from
        // ECheck.Models.API02.UserUnsignedData.memoList), so no new DB migration is needed.
        /// <summary> 補充記載資訊 (如假處分退票記載) </summary>
        [StringLength(235, MinimumLength = 1)]
        [Display(Name = "補充記載資訊")]
        [JsonProperty("memoList")]
        [JsonPropertyName("memoList")]
        public string? memoList { get; set; }

        /// <summary> 附言欄 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80)]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string comment { get; set; } = "";

        /// <summary> 發票人/背書人/改存人執行交易時使用的IP位址 (必要) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(15, MinimumLength = 8)]
        [Display(Name = "操作者 IP")]
        [JsonProperty("client_ip")]
        [JsonPropertyName("client_ip")]
        public string client_ip { get; set; } = "";
    }

    /// <summary> 免簽章常規支票細部資訊欄位 </summary>
    public class CheckInfo
    {
        /// <summary> 是否註記「禁止背書轉讓」 (預設為 false) </summary>
        [Required]
        [Display(Name = "是否禁止背書轉讓")]
        [JsonProperty("payeeOnly")]
        [JsonPropertyName("payeeOnly")]
        public bool payeeOnly { get; set; } = false; // [cite: 200]

        /// <summary> 付款銀行所在地縣市代碼 (參照戶役政代碼格式) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(5, MinimumLength = 5)]
        [RegularExpression(@"^\d{5}$")]
        [Display(Name = "付款地")]
        [JsonProperty("payingPlace")]
        [JsonPropertyName("payingPlace")]
        public string payingPlace { get; set; } // [cite: 200]

        /// <summary> 付款行清晰中文名稱 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "付款行名稱")]
        [JsonProperty("payingBkName")]
        [JsonPropertyName("payingBkName")]
        public string payingBkName { get; set; } // [cite: 200]

        /// <summary> 付款行聯絡電話 (區碼與電話號碼須以 '-' 符號隔開) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(20, MinimumLength = 8)]
        [RegularExpression(@"^\d{2,4}-\d{6,8}$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "付款行電話")]
        [JsonProperty("payingBkTel")]
        [JsonPropertyName("payingBkTel")]
        public string payingBkTel { get; set; } // [cite: 200]

        /// <summary> 發票人戶名 (付款人遮罩姓名或完整商號，採CNS及Base64轉碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "發票人戶名")]
        [JsonProperty("drwr")]
        [JsonPropertyName("drwr")]
        public string drwr { get; set; } // [cite: 205]

        /// <summary> 發票人登記之營業所、住所或居所之縣市代碼 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(5, MinimumLength = 5)]
        [Display(Name = "發票地")]
        [JsonProperty("drwrPlace")]
        [JsonPropertyName("drwrPlace")]
        public string drwrPlace { get; set; } // [cite: 205]

        /// <summary> 呈現於支票樣張及背書歷程之執票人遮罩戶名 (採CNS及Base64轉碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "執票人遮罩戶名")]
        [JsonProperty("maskName")]
        [JsonPropertyName("maskName")]
        public string maskName { get; set; } // [cite: 205]

        /// <summary> 政府採購網押標金用途專屬資料 (非押標金用途本支時免提) </summary>
        // Nullable (not "= null!;"): a non-nullable reference-type property with no [Required] override is
        // still implicitly treated as required by ASP.NET Core's [ApiController] model validation (based on
        // nullable-reference-type annotations), independent of this class's own doc comment ("非押標金用途本支時免提"
        // - not needed unless for bid-bond purposes) or the sibling UserUnsignedData.bonds field (already
        // nullable) - see AliasDB.bankInfoDB in BankDBModels.cs for the same pattern/root cause previously
        // fixed here. Left non-nullable, SendCheck/GetBase64ToSign rejected every normal (non-bond) check
        // with "The bonds field is required." even though nothing in the payload is meant to need it.
        [JsonProperty("bonds")]
        [JsonPropertyName("bonds")]
        public Bonds? bonds { get; set; } // [cite: 205]

        /// <summary> 執票人所需之對帳及銷帳單據資料陣列 </summary>
        // Nullable for the same reason as bonds above.
        [JsonProperty("proofs")]
        [JsonPropertyName("proofs")]
        public List<Proof>? proofs { get; set; } // [cite: 47, 205]

        /// <summary> 一般用途本行支票(checkType='62')跨機構平台專用資訊 </summary>
        // Nullable for the same reason as bonds above.
        [JsonProperty("bankCheck")]
        [JsonPropertyName("bankCheck")]
        public BankCheck? bankCheck { get; set; } // [cite: 215]

        /// <summary> 發票人或背書人進行簽章授權交易時的操作端 IPv4 位址 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(15, MinimumLength = 8)]
        [RegularExpression(@"^((25[0-5]|2[0-4]\d|[01]?\d\d?)\.){3}(25[0-5]|2[0-4]\d|[01]?\d\d?)$", ErrorMessage = "請輸入正確的 IPv4 位址")]
        [Display(Name = "操作者 IP")]
        [JsonProperty("client_ip")]
        [JsonPropertyName("client_ip")]
        public string client_ip { get; set; } // [cite: 215]
    }

    /// <summary>
    /// 押標金用途本行支票專屬資料欄位 (僅限 txType="01" 且 checkType="62" 使用) [cite: 205]
                /// </summary>
    public class Bonds
    {
        /// <summary> 政府採購標案案號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(30)]
        [Display(Name = "標案案號")]
        [JsonProperty("tender")]
        [JsonPropertyName("tender")]
        public string tender { get; set; } // [cite: 205]

        /// <summary> 招標機關代碼 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(30)]
        [Display(Name = "招標機關代碼")]
        [JsonProperty("tenderingCode")]
        [JsonPropertyName("tenderingCode")]
        public string tenderingCode { get; set; } // [cite: 205]

        /// <summary> 招標機關統一編號 (無資料時空白) </summary>
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "招標機關統一編號")]
        [JsonProperty("tenderingID")]
        [JsonPropertyName("tenderingID")]
        public string tenderingID { get; set; } // [cite: 205]

        /// <summary> 招標傳輸次數 (公告序號) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2)]
        [Display(Name = "招標傳輸次數")]
        [JsonProperty("tenderNo")]
        [JsonPropertyName("tenderNo")]
        public string tenderNo { get; set; } // [cite: 205]

        /// <summary> 投標廠商統一編號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "投標廠商統一編號")]
        [JsonProperty("bidders")]
        [JsonPropertyName("bidders")]
        public string bidders { get; set; } // [cite: 205]

        /// <summary> 投標廠商之商業登記名稱 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80)]
        [Display(Name = "投標廠商名稱")]
        [JsonProperty("biddersName")]
        [JsonPropertyName("biddersName")]
        public string biddersName { get; set; } // [cite: 205]

        /// <summary> 投標廠商之指定入帳解繳帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16)]
        [Display(Name = "投標廠商入帳帳號")]
        [JsonProperty("biddersAccount")]
        [JsonPropertyName("biddersAccount")]
        public string biddersAccount { get; set; } // [cite: 205]

        /// <summary> 本行支票申購者統一編號或身分證字號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "申購者統編/身分證")]
        [JsonProperty("applicationID")]
        [JsonPropertyName("applicationID")]
        public string applicationID { get; set; } // [cite: 205]

        /// <summary> 本行支票申購者姓名 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068)]
        [Display(Name = "申購者姓名")]
        [JsonProperty("applicationName")]
        [JsonPropertyName("applicationName")]
        public string applicationName { get; set; } // [cite: 205]
    }

    /// <summary> 銷帳、對帳單據明細資訊項目 [cite: 47] </summary>
    public class Proof
    {
        /// <summary> 單據名稱 (例如：統一發票、銷貨單號、公文文號等) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80)]
        [Display(Name = "單據名稱")]
        [JsonProperty("proofName")]
        [JsonPropertyName("proofName")]
        public string proofName { get; set; } // [cite: 215]

        /// <summary> 單據號碼、銷帳編號或公文號碼 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(50)]
        [Display(Name = "單據號碼/銷帳編號")]
        [JsonProperty("proofNumber")]
        [JsonPropertyName("proofNumber")]
        public string proofNumber { get; set; } // [cite: 215]

        /// <summary> 單據或原始資料交易日期，格式：8碼日期 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "單據日期")]
        [JsonProperty("proofDate")]
        [JsonPropertyName("proofDate")]
        public string proofDate { get; set; } // [cite: 215]

        /// <summary> 單據附件實體檔案內容 (經Base64編碼，長度不得大於 1 Mbytes) </summary>
        [Display(Name = "單據附件檔案")]
        [JsonProperty("attachFile")]
        [JsonPropertyName("attachFile")]
        public string attachFile { get; set; } // [cite: 215]
    }

    /// <summary>
    /// 一般用途本行支票跨機構平台傳送資訊 (當 checkType = "62" 時必要) [cite: 215]
                /// </summary>
    public class BankCheck
    {
        /// <summary> 本行支票申購者之姓名 (採CNS與Base64編碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068)]
        [Display(Name = "申購者姓名")]
        [JsonProperty("applicationName")]
        [JsonPropertyName("applicationName")]
        public string applicationName { get; set; } // [cite: 215]

        /// <summary> 本行支票申購者之統一編號或身分證字號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "申購者統編/身分證")]
        [JsonProperty("applicationID")]
        [JsonPropertyName("applicationID")]
        public string applicationID { get; set; } // [cite: 215]

        /// <summary> 銀行約定之申購目的及用途分類代碼 (2碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "申購目的及用途代碼")]
        [JsonProperty("applicationPurpCod")]
        [JsonPropertyName("applicationPurpCod")]
        public string applicationPurpCod { get; set; } // [cite: 215]

        /// <summary> 申購目的及用途之中文具體說明 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(200)]
        [Display(Name = "申購目的及用途說明")]
        [JsonProperty("applicationPurpDesc")]
        [JsonPropertyName("applicationPurpDesc")]
        public string applicationPurpDesc { get; set; } // [cite: 215]

        /// <summary> 附言欄 (如：註記押標金用途等，無資料時可空白) </summary>
        [StringLength(80)]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string comment { get; set; } = "n/a"; // [cite: 215]
    }

    #endregion
}