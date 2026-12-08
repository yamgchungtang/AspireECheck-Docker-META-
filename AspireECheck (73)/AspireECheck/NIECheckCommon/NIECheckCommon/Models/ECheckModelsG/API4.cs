using AutoMapper;
using ECheck.Models.API01;
using Newtonsoft.Json;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ECheck.Models.API04
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 電子支票申請作業 API 請求訊息外層[cite: 7]
    /// URL: https://{echeck-host}/ECHECK_API/V1/apply/operECheck[cite: 7]
    /// HTTP Method: POST[cite: 7]
    /// </summary>
    public class OperECheckRequest
    {
        /// <summary> 發送此API的銀行代號 (若由票交所代操作則為 "9990250") </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } //[cite: 7]

        /// <summary> 電子支票平台代號，固定為 "9990000" </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } //[cite: 7]

        /// <summary> 系統交易編號，由發送此API的銀行編列 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } //[cite: 7]

        /// <summary> 交易日期時間，格式：yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } //[cite: 7]

        /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "重送交易註記")]
        [JsonProperty("flagType")]
        [JsonPropertyName("flagType")]
        public bool flagType { get; set; } = false; //[cite: 7]

        /// <summary>
        /// 交易型態 (01:退回, 02:作廢, 03:融資註記, 04:取消融資註記, 
        /// 05:撤銷付款委託, 06:取消撤銷付款委託, 07:當日提示, 08:假處份退票, 09:撤銷假處份)
        /// </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(0[1-9])$", ErrorMessage = "{0}必須為 01 到 09 之間的代碼")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } //[cite: 7]

        /// <summary> API交易明細資料內容區塊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } //[cite: 7]
    }

    public class OperECheckRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
        /// <summary> 是否為重送交易 (true:重送, false:非重送) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "重送交易註記")]
        [JsonProperty("flagType")]
        [JsonPropertyName("flagType")]
        public bool flagType { get; set; } = false; 

        /// <summary>
        /// 交易型態 (01:退回, 02:作廢, 03:融資註記, 04:取消融資註記, 
        /// 05:撤銷付款委託, 06:取消撤銷付款委託, 07:當日提示, 08:假處份退票, 09:撤銷假處份, 10:利益償還（V4 新增，完整流程詳見 Phase 1）)
        /// </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(0[1-9]|10)$", ErrorMessage = "{0}必須為 01 到 10 之間的代碼")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } = default!;

        //public ECheck.Models.API07.TxListItem? ToTxListItem(OperECheckRequest<UserUnsignedData> request, IMapper mapper)
        //{
        //    ECheck.Models.API07.TxListItem? txListItem = new ECheck.Models.API07.TxListItem();
        //    try
        //    {
        //        var VV = request.TransData.userUnsignedData;
        //        txListItem = mapper.Map<ECheck.Models.API07.TxListItem>(VV);
        //        txListItem.txTransType = (int.Parse(request.txType) + 4).ToString("D2");
        //        txListItem.txDate = this.txDateTime.Substring(0, 8);

        //        txListItem.txTransType = (int.Parse(request.txType) + 4).ToString("D2");
        //        txListItem.txDate = this.txDateTime.Substring(0, 8);

        //        switch (request.txType)
        //        {
        //            case "01"://"005"：退回； 
        //                {
        //                    txListItem.issueBkCod = VV.checkBaseInfo.payingBkCod;
        //                    txListItem.issueAcctInfo = VV.checkBaseInfo.drwrAcctNo;
        //                    var userSignedInfo = request.TransData.ToUserSignedInfo(mapper);
        //                    txListItem.acceptBkCod = userSignedInfo.signedPayload.payeeInfo.payeeBkCod;
        //                    txListItem.acceptAcctInfo = userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo;
        //                    txListItem.acceptNo = userSignedInfo.signedPayload.payeeInfo.payeeNo;
        //                    txListItem.acceptIdNo = userSignedInfo.signedPayload.payeeInfo.payeeIdNo;
        //                }
        //                break;
        //            case "02"://"006"：作廢； 
        //                {
        //                    txListItem.issueBkCod = VV.checkBaseInfo.payingBkCod;
        //                    txListItem.issueAcctInfo = VV.checkBaseInfo.drwrAcctNo;
        //                    //var endorserSignedInfo = request.TransData.ToEndorseSignedInfo(mapper);
        //                    //txListItem.acceptBkCod = endorserSignedInfo.signedPayload.endorseeInfo.endorseeBkCod;
        //                    //txListItem.acceptAcctInfo = endorserSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo;
        //                    //txListItem.acceptNo = VV.;
        //                    //txListItem.acceptIdNo = endorserSignedInfo.signedPayload.endorseeInfo.endorseeIdNo;
        //                }

        //                break;
        //            case "03":
        //                {
        //                    request.TransData.ToCheckBaseInfoForDeposit(mapper);
        //                    txListItem.issueBkCod = VV.payingBkCod;
        //                    txListItem.issueAcctInfo = VV.drwrAcctNo;
        //                    //var depositCheckInfo = request.TransData.depositCheckInfo;
        //                    txListItem.acceptBkCod = request.TransData.depositCheckInfo.holderinfo.holderBkCod;
        //                    txListItem.acceptAcctInfo = request.TransData.depositCheckInfo.holderinfo.holderAcctInfo;
        //                    txListItem.acceptNo = request.TransData.depositCheckInfo.holderinfo.holderNo;
        //                    txListItem.acceptIdNo = request.TransData.depositCheckInfo.holderinfo.holderName;
        //                }
        //                break;
        //        }

        //        return txListItem;
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the exception or handle it as needed
        //        // For now, we can just return null to indicate failure
        //        return null;
        //    }
        //}
        public ECheck.Models.API07.TxListItem? ToTxListItem(OperECheckRequest<UserUnsignedData> request,CheckDBEx checkDBEx, IMapper mapper)
        {
            // BUGFIX: same fix as ECheckTransferRequest<T>.ToTxListItem in API1.cs and
            // DepAccountRequest<T>.ToTxListItem in API2.cs - checkNo/checkD/checkType/payingBkCod/
            // drwrAcctNo are NOT NULL columns on the TxListItem DB table, but only exist as properties
            // on CheckInfoTrace (the derived class), not on the base ECheck.Models.API07.TxListItem this
            // method used to build/map into. On top of that, no CreateMap<CheckDBEx, TxListItem-or-
            // CheckInfoTrace> was ever configured (now added in AutoMapperProfile.cs), so the
            // mapper.Map<...>(checkDBEx) call below always threw AutoMapperMappingException, silently
            // swallowed by this method's own catch-and-return-null - meaning this method never actually
            // returned a usable object at all before this fix.
            NIECheckCommon.Models.CheckInfoTrace txListItem = new NIECheckCommon.Models.CheckInfoTrace();
            try
            {
            //    var checkBaseInfo = mapper.Map<>(checkDBEx);/*request.TransData.userUnsignedData*/;
                txListItem = mapper.Map<NIECheckCommon.Models.CheckInfoTrace>(checkDBEx);
                txListItem.txTransType = (int.Parse(request.txType) + 4).ToString("D2");
                txListItem.txDate = this.txDateTime.Substring(0, 8);

                //txListItem.txTransType = (int.Parse(request.txType) + 4).ToString("D2");
                //txListItem.txDate = this.txDateTime.Substring(0, 8);


                txListItem.issueBkCod = checkDBEx.payingBkCod;
                txListItem.issueAcctInfo = checkDBEx.drwrAcctNo;
                // NOTE: this used to also compute `var userSignedInfo = request.TransData.ToUserSignedInfo(mapper);`
                // here, but that local variable was never actually used below - every acceptBkCod/acceptAcctInfo/
                // acceptNo/acceptIdNo assignment reads checkDBEx.userSignedInfo (the check's own stored signed
                // history), not this local. ToUserSignedInfo() PKCS#7-decodes request.TransData.userSignedSignature,
                // which is null for every bare-payload action call (作廢/退回/融資註記/etc. all POST just the inner
                // UserUnsignedData with no separate signature field) - so the dead call threw on every such
                // request, was swallowed by this method's own catch below, and left the caller (AlterCheck01)
                // dereferencing a null CheckInfoTrace. Removed as unused dead code.
                // Rewritten with null-conditional (?.) chains instead of the previous "X != null ? X.a.b.c :
                // ..." ternaries: those only guarded the FIRST hop (e.g. depositCheckInfo != null) before
                // dereferencing two or three more levels (.holderInfo.holderBkCod /
                // .signedPayload.endorseeInfo.endorseeBkCod / .signedPayload.payeeInfo.payeeBkCod)
                // unconditionally - any one of those nested objects being null (e.g. a userSignedInfo
                // present but with a null signedPayload/payeeInfo) threw NullReferenceException right here.
                // A void/退回/etc. action on a check with an unusual issuance/transfer history can easily hit
                // that. ?? falls through to the next candidate exactly like the original first-match-wins
                // ternary did, but every hop is null-safe now.
                txListItem.acceptBkCod = checkDBEx.depositCheckInfo?.holderInfo?.holderBkCod
                    ?? checkDBEx.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeBkCod
                    ?? checkDBEx.userSignedInfo?.signedPayload?.payeeInfo?.payeeBkCod;

                txListItem.acceptAcctInfo = checkDBEx.depositCheckInfo?.holderInfo?.holderAcctNo
                    ?? checkDBEx.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeAcctInfo
                    ?? checkDBEx.userSignedInfo?.signedPayload?.payeeInfo?.payeeAcctInfo;

                txListItem.acceptNo = checkDBEx.depositCheckInfo?.holderInfo?.holderNo
                    ?? checkDBEx.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeNo
                    ?? checkDBEx.userSignedInfo?.signedPayload?.payeeInfo?.payeeNo;

                txListItem.acceptIdNo = checkDBEx.depositCheckInfo?.holderInfo?.holderName
                    ?? checkDBEx.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeIdNo
                    ?? checkDBEx.userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo;

                // BUGFIX: acceptBkCod/acceptAcctInfo/acceptNo/acceptIdNo are NOT NULL columns on the
                // TxListItem DB table (acceptAcctInfo nvarchar(16), acceptBkCod nvarchar(9), acceptNo
                // nvarchar(2), acceptIdNo nvarchar(1078) - all IsRequired()). This ToTxListItem overload
                // is used for txType 03/04 (融資註記/取消融資註記) and other actions on a check that was
                // never deposited, endorsed, or payee-signed - so depositCheckInfo/endorseSignedInfo/
                // userSignedInfo above can all legitimately be null (or missing the relevant nested
                // payload), leaving every one of these four ?? chains at null. SaveChangesAsync then threw
                // "無法插入 NULL 值到資料行 'acceptAcctInfo'...INSERT 失敗" (Error 515) - uncaught by
                // SignedDataServiceWithDb's DbUpdateConcurrencyException-only catch, so it propagated and
                // failed the whole request. Defaulting to a single space here, same convention already
                // used for memoList/comment just below and in API1.cs/API2.cs's sibling ToTxListItem
                // overloads, since there is no real "acceptor" for these tx types.
                txListItem.acceptBkCod ??= " ";
                txListItem.acceptAcctInfo ??= " ";
                txListItem.acceptNo ??= " ";
                txListItem.acceptIdNo ??= " ";

                // checkNo/checkD/checkType/payingBkCod/drwrAcctNo - explicit, defensive assignment
                // straight from checkDBEx, on top of whatever the mapper.Map<CheckInfoTrace>(checkDBEx)
                // call above already copied by name, in case that mapping is ever narrowed later.
                txListItem.checkNo = checkDBEx.checkNo;
                txListItem.checkD = checkDBEx.checkD;
                txListItem.checkType = checkDBEx.checkType;
                txListItem.payingBkCod = checkDBEx.payingBkCod;
                txListItem.drwrAcctNo = checkDBEx.drwrAcctNo;

                // prsnClrgD (提示交換日) now lives on CheckInfoTrace itself (moved up from
                // TxListItem, the DB-entity subclass), so it's copied here defensively alongside the fields
                // above - checkDBEx.prsnClrgD already holds the real value (see AlterCheck's own
                // operECheckResponse.prsnClrgD = checkInfoDBNew.prsnClrgD a few lines after this call), but
                // nothing previously carried it from checkDBEx onto the trace object this method builds, so
                // every SignedDataMsgDB.txListItem row ended up stuck at TxListItem's "99999999" sentinel
                // default regardless of the check's actual presentment date.
                txListItem.prsnClrgD = checkDBEx.prsnClrgD;

                // memoList/comment are also NOT NULL columns on TxListItem - same fix as API1.cs/API2.cs's
                // ToTxListItem.
                txListItem.memoList ??= " ";
                txListItem.comment ??= " ";

               return txListItem;
            }
            catch (Exception ex)
            {
                // BUGFIX: same fix already applied to the sibling ToTxListItem overloads in API1.cs/
                // API2.cs - silently returning null here let a real failure masquerade as a
                // NullReferenceException two hops away, at whichever caller dereferences this method's
                // result with no null-check (e.g. AlterCheck01). Rethrow wrapped instead, so the actual
                // cause is reported.
                throw new InvalidOperationException($"ToTxListItem 失敗 (txType={request?.txType}): {ex.Message}", ex);
            }
        }

    }
    /// <summary>
    /// 申請作業 API 回應訊息格式[cite: 7]
    /// </summary>
    public class OperECheckResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        ///// <summary> 同請求訊息的發送行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } //[cite: 7]

        ///// <summary> 同請求訊息的目的行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } //[cite: 7]

        ///// <summary> 同請求訊息的系統交易編號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } //[cite: 7]

        ///// <summary> 同請求訊息的交易日期時間 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } //[cite: 7]

        ///// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } //[cite: 7]

        ///// <summary> 回應代碼的中文訊息說明 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } //[cite: 7]

        /// <summary> 對帳日期，指此筆交易的報表對帳營業日期，格式yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } //[cite: 7]

        /// <summary> 提示交換日 (若 txType="07" 且 rCode 為 "0000" 則為必要) </summary>
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "提示交換日")]
        [JsonProperty("prsnClrgD")]
        [JsonPropertyName("prsnClrgD")]
        public string prsnClrgD { get; set; } //[cite: 7]

        /// <summary> 申請作業成功後傳回之支票狀態 (若 rCode 為 "0000" 則為必要) 
        /// 註：支票狀態，依據txType 傳回不同的支票狀態： 
        /// "01"(退回)：退回 
        /// "02"(作廢)：作廢 
        /// "03"(融資註記)：支票目前的執票人支票狀態，如"存入託收"、"退票" 
        /// "04"(取消融資註記)：支票目前的執票人支票狀態，如"存入託收"、"退票" 
        /// "05"(撤銷付款委託)：支票目前發票人支票狀態，如"簽發"、"退票" 
        /// "06"(取消撤銷付款委託)：支票目前發票人支票狀態，如"簽發"、"退票" 
        /// "07"(當日提示)：支票目前的執票人支票狀態，如"存入託收" 
        /// "08"(假處份退票)：支票目前的發票人支票狀態，如"提示交換中"、"退票" 
        /// "09"(撤銷假處份)：支票目前的執票人支票狀態，如"退票" 
        /// "10"(利益償還)：V4 新增，支票狀態更新為「利益償還」，生命週期結束（完整流程詳見 Phase 1） 
        /// </summary>
        [StringLength(20, MinimumLength = 1)]
        [Display(Name = "支票狀態")]
        [JsonProperty("checkStatus")]
        [JsonPropertyName("checkStatus")]
        public string checkStatus { get; set; } //[cite: 7]
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    /// <summary>
    /// JSON 格式交易資料內容 (申請作業專用)[cite: 7]
    /// </summary>
    public class TransData
    {
        /// <summary> 電子支票交易中無需簽章與加密欄位 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public UserUnsignedData userUnsignedData { get; set; } //[cite: 7]
    }

    #endregion

    #region 3. 非簽章常規檢核區塊模型 (UserUnsignedData)

    /// <summary>
    /// 電子支票交易中無需簽章與加密之內容[cite: 7]
    /// </summary>
    public class UserUnsignedData
    {
        /// <summary> 電子支票基本資訊 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "電子支票基本資訊")]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } //[cite: 7]

        /// <summary> 融資資訊區塊 (txType="03" 時為必要) </summary>
        [Display(Name = "融資資訊")]
        [JsonProperty("discntInfo")]
        [JsonPropertyName("discntInfo")]
        public DiscntInfo? discntInfo { get; set; } //[cite: 7]

        /// <summary> 執票人提示行與帳號資訊 (txType="10" 利益償還時為必要；完整流程詳見 Phase 1) </summary>
        [Display(Name = "執票人提示行與帳號資訊")]
        [JsonProperty("payeeInfo")]
        [JsonPropertyName("payeeInfo")]
        public PayeeInfo? payeeInfo { get; set; }

        /// <summary> 單據資料陣列 </summary>
        [Display(Name = "單據資料")]
        [JsonProperty("proofs")]
        [JsonPropertyName("proofs")]
        public List<Proof>? proofs { get; set; } //[cite: 7]

        /// <summary> 補充記載資訊 (txType="08"與"09"為必要，如假處分資訊) </summary>
        [StringLength(235, MinimumLength = 1)]
        [Display(Name = "補充記載資訊")]
        [JsonProperty("memoList")]
        [JsonPropertyName("memoList")]
        public string? memoList { get; set; } //[cite: 7]

        /// <summary> 附言欄，無資料時可省略 </summary>
        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string? comment { get; set; } = "n/a"; //[cite: 7]
    }

    /// <summary>
    /// 執票人提示行與帳號資訊 (operECheck txType="10" 利益償還專用，V4 新增，完整流程詳見 Phase 1)[cite: 7]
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
        public string payeeBkCod { get; set; } //[cite: 7]

        /// <summary> 執票人帳號，右靠左補 0，需填滿 16 位 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "{0}固定為 16 碼")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "{0}必須為 16 碼數字")]
        [Display(Name = "執票人帳號")]
        [JsonProperty("payeeAcctInfo")]
        [JsonPropertyName("payeeAcctInfo")]
        public string payeeAcctInfo { get; set; } //[cite: 7]
    }

    /// <summary>
    /// 電子支票基本資訊共用結構[cite: 7]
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
        public string checkNo { get; set; } //[cite: 7]

        /// <summary> 支票票載發票日，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}必須為 8 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; } //[cite: 7]

        /// <summary> 支票種類 (61:電子支票, 62:電子本行支票) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(61|62)$", ErrorMessage = "{0}必須為 '61' 或 '62'")]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; } //[cite: 7]

        /// <summary> 付款行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; } //[cite: 7]

        /// <summary> 發票人於付款行開立之支票存款帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [RegularExpression(@"^\d{1,9}$")]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; } //[cite: 7]
    }

    /// <summary>
    /// 融資資訊物件 (txType="03" 融資註記時為必要)[cite: 7]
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
        public string discntBkCod { get; set; } //[cite: 7]

        /// <summary> 融資備償專戶帳號，右靠左補0填滿16位 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "融資備償專戶帳號")]
        [JsonProperty("discntAcctNo")]
        [JsonPropertyName("discntAcctNo")]
        public string discntAcctNo { get; set; } //[cite: 7]

        /// <summary> 融資申請人身分證字號或統編 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "融資申請人ID")]
        [JsonProperty("discntID")]
        [JsonPropertyName("discntID")]
        public string discntID { get; set; } //[cite: 7]
    }

    /// <summary> 
    /// 銷帳、對帳單據明細資訊項目[cite: 7] 
    /// </summary>
    public class Proof
    {
        /// <summary> 單據名稱 (例如：統一發票、銷貨單號、公文文號等) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "單據名稱")]
        [JsonProperty("proofName")]
        [JsonPropertyName("proofName")]
        public string proofName { get; set; } //[cite: 7]

        /// <summary> 單據號碼、銷帳編號或公文號碼 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(50, MinimumLength = 1)]
        [Display(Name = "單據號碼/銷帳編號")]
        [JsonProperty("proofNumber")]
        [JsonPropertyName("proofNumber")]
        public string proofNumber { get; set; } //[cite: 7]

        /// <summary> 單據或原始資料交易日期，格式：8碼日期 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$")]
        [Display(Name = "單據日期")]
        [JsonProperty("proofDate")]
        [JsonPropertyName("proofDate")]
        public string proofDate { get; set; } //[cite: 7]

        /// <summary> 附件檔案內容 (經Base64編碼，長度不得大於 1 Mbytes) </summary>
        [Display(Name = "單據附件檔案")]
        [JsonProperty("attachFile")]
        [JsonPropertyName("attachFile")]
        public string attachFile { get; set; } //[cite: 7]
    }

    #endregion
}