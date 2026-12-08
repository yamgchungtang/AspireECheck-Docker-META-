using AutoMapper;
using ECheck.Models.API01;
using Newtonsoft.Json;
using Newtonsoft.Json;
using System;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization;

namespace ECheck.Models.API02
{
    #region 1. 基礎電文外層模型 (API Request & Response Envelopes)

    /// <summary>
    /// 帳號確認及存入託收 API 請求訊息外層[cite: 5]
    /// URL: https://{銀行 host}/ECHECK_API/V1/transfer/depAccount[cite: 5]
    /// HTTP Method: POST[cite: 5]
    /// </summary>
    public class DepAccountRequest_NOUSE
    {
        /// <summary> 對應發送交易的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } //[cite: 5]

        /// <summary> 接收此API的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } //[cite: 5]

        /// <summary> 系統交易編號，7碼數字 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } //[cite: 5]

        /// <summary> 交易日期時間，格式：yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } //[cite: 5]

        /// <summary> 交易型態 (01:簽發支票, 02:背書轉讓, 03:改存, 04:退回) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(01|02|03|04)$", ErrorMessage = "{0}必須為 01, 02, 03 或 04")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } //[cite: 5]

        /// <summary> 對帳日期，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } //[cite: 5]

        /// <summary> API交易明細資料內容區塊 </summary>
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData TransData { get; set; } //[cite: 5]
    }

    public class DepAccountRequest<T_UserUnsignedData> : NIECheckCommon.Models.ECheckModelsG.Request<T_UserUnsignedData>
    {
        /// <summary>
        /// 覆寫（隱藏）基底 Request&lt;T&gt;.TransData，改用 depAccount 專屬的 TransData 型別（本檔案上方的
        /// ECheck.Models.API02.TransData），而非所有 API 共用的泛型 TransData&lt;T&gt;。
        /// 原因：V4 規格只將 depAccount 的 endorseSignedInfo 更名為 endorserSignedInfo，簽發申請/
        /// 背書轉讓(depECheck)等其餘共用 Request&lt;T&gt;.TransData 的 API 仍沿用舊名稱，兩者不能再共用
        /// 同一個 TransData 型別，否則會把 depECheck 的欄位名也一併改掉。
        /// </summary>
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public new ECheck.Models.API02.TransData TransData { get; set; } = new();

        /// <summary> 交易型態 (01:簽發支票, 02:背書轉讓, 03:改存, 04:退回) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        [RegularExpression(@"^(01|02|03|04)$", ErrorMessage = "{0}必須為 01, 02, 03 或 04")]
        [Display(Name = "交易型態")]
        [JsonProperty("txType")]
        [JsonPropertyName("txType")]
        public string txType { get; set; } = null!;

        /// <summary> 對帳日期，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } = null!;

        public ECheck.Models.API07.TxListItem? ToTxListItem(DepAccountRequest<T_UserUnsignedData> request, IMapper mapper)
        {
            // BUGFIX: same fix as ECheckTransferRequest<T>.ToTxListItem in API1.cs - this used to build
            // "new ECheck.Models.API07.TxListItem()" (the base class), but checkNo/checkD/checkType/
            // payingBkCod/drwrAcctNo are NOT NULL columns on the TxListItem DB table that only exist as
            // properties on CheckInfoTrace (the derived class), so they were structurally impossible to
            // set on the base-typed object this method used to build. Constructing a CheckInfoTrace here
            // instead (upcast to the same base return type) lets them actually be set below.
            NIECheckCommon.Models.CheckInfoTrace txListItem = new NIECheckCommon.Models.CheckInfoTrace();
            try
            {
                switch (request.txType)
                {
                    case "01":
                        {
                            // txListItem is already the fresh instance from the top of this method - see
                            // the identical fix (and its full explanation) applied to
                            // ECheckTransferRequest<T>.ToTxListItem in API1.cs: TxListItem shares no field
                            // names with CheckBaseInfoForUserSigned, no CreateMap was ever configured, and
                            // every [Required] field is explicitly set below anyway.
                            //
                            // Unlike the SendCheck (API01) flow, the public DepAccount action only binds
                            // userUnsignedData (no raw userSignedSignature parameter exists on that endpoint),
                            // so TransData.userSignedSignature is routinely null here and
                            // ToCheckBaseInfoForUserSigned/ToUserSignedInfo (which both require it to PKCS#7-
                            // decode) would throw. Prefer the already-structured TransData.userSignedInfo when
                            // a caller supplied it directly (e.g. NIECheck's own internal rollback call site at
                            // IssueController.cs ~line 3266), falling back to PKCS#7 decoding only when a raw
                            // signature is actually present. txListItem/checkInfoTrace is a best-effort audit
                            // record here, not the primary business payload - so when neither source is
                            // available we simply leave these fields unset rather than failing the request.
                            // request.TransData.userSignedInfo is now UserSignedInfoDepAccount (depAccount-
                            // only type - see that property's declaration above), while the inherited
                            // ToUserSignedInfo(mapper) fallback still returns the shared
                            // ECheck.Models.API02.UserSignedInfo (used by depECheck and the other APIs on
                            // the shared TransData<T> base) - the two wrapper types differ, but their
                            // .signedPayload is the same shared UserSignedSignaturePayload type either way,
                            // so only that nested value is carried across here.
                            ECheck.Models.API02.UserSignedSignaturePayload? signedPayload = request.TransData.userSignedInfo?.signedPayload;
                            if (signedPayload == null && !string.IsNullOrEmpty(request.TransData.userSignedSignature))
                            {
                                signedPayload = request.TransData.ToUserSignedInfo(mapper)?.signedPayload;
                            }

                            txListItem.txTransType = request.txType;
                            txListItem.txDate = this.txDateTime.Substring(0, 8);

                            if (signedPayload?.checkBaseInfo != null)
                            {
                                txListItem.issueBkCod = signedPayload.checkBaseInfo.payingBkCod;
                                txListItem.issueAcctInfo = signedPayload.checkBaseInfo.drwrAcctNo;
                                // checkNo/checkD/checkType/payingBkCod/drwrAcctNo - see BUGFIX comment above
                                // this method. Same CheckBaseInfo shape as API1.cs's VV, just reached via
                                // signedPayload.checkBaseInfo here instead.
                                txListItem.checkNo = signedPayload.checkBaseInfo.checkNo;
                                txListItem.checkD = signedPayload.checkBaseInfo.checkD;
                                txListItem.checkType = signedPayload.checkBaseInfo.checkType;
                                txListItem.payingBkCod = signedPayload.checkBaseInfo.payingBkCod;
                                txListItem.drwrAcctNo = signedPayload.checkBaseInfo.drwrAcctNo;
                            }
                            if (signedPayload?.payeeInfo != null)
                            {
                                txListItem.acceptBkCod = signedPayload.payeeInfo.payeeBkCod;
                                txListItem.acceptAcctInfo = signedPayload.payeeInfo.payeeAcctInfo;
                                txListItem.acceptNo = signedPayload.payeeInfo.payeeNo;
                                txListItem.acceptIdNo = signedPayload.payeeInfo.payeeIdNo;
                            }
                        }
                        break;
                    case "02":
                    case "04":
                        {
                            // See the case "01" comment above - same reasoning applies here: prefer the
                            // already-structured TransData.endorserSignedInfo when supplied directly, falling
                            // back to PKCS#7 decoding only when a raw endorserSignedSignature is present,
                            // since the public DepAccount action never binds one.
                            // request.TransData.endorserSignedInfo is now EndorseSignedInfoDepAccount
                            // (depAccount-only type), while the inherited ToEndorseSignedInfo(mapper)
                            // fallback still returns the shared ECheck.Models.API02.EndorseSignedInfo -
                            // the two wrapper types differ, but their .signedPayload is the same shared
                            // EndorserSignedSignaturePayload type either way, so only that nested value
                            // is carried across here.
                            ECheck.Models.API02.EndorserSignedSignaturePayload? signedPayload = request.TransData.endorserSignedInfo?.signedPayload;
                            if (signedPayload == null && !string.IsNullOrEmpty(request.TransData.endorserSignedSignature))
                            {
                                signedPayload = request.TransData.ToEndorseSignedInfo(mapper)?.signedPayload;
                            }

                            txListItem.txTransType = request.txType;
                            txListItem.txDate = this.txDateTime.Substring(0, 8);

                            if (signedPayload?.endorserInfo != null)
                            {
                                txListItem.issueBkCod = signedPayload.endorserInfo.endorserBank;
                                txListItem.issueAcctInfo = signedPayload.endorserInfo.endorserAcct;
                            }
                            if (signedPayload?.checkBaseInfo != null)
                            {
                                // checkNo/checkD/checkType/payingBkCod/drwrAcctNo - see BUGFIX comment above
                                // this method. EndorserSignedSignaturePayload carries its own checkBaseInfo
                                // (same CheckBaseInfo shape) alongside endorserInfo/endorseeInfo.
                                txListItem.checkNo = signedPayload.checkBaseInfo.checkNo;
                                txListItem.checkD = signedPayload.checkBaseInfo.checkD;
                                txListItem.checkType = signedPayload.checkBaseInfo.checkType;
                                txListItem.payingBkCod = signedPayload.checkBaseInfo.payingBkCod;
                                txListItem.drwrAcctNo = signedPayload.checkBaseInfo.drwrAcctNo;
                            }
                            if (signedPayload?.endorseeInfo != null)
                            {
                                txListItem.acceptBkCod = signedPayload.endorseeInfo.endorseeBkCod;
                                txListItem.acceptAcctInfo = signedPayload.endorseeInfo.endorseeAcctInfo;
                                txListItem.acceptNo = signedPayload.endorseeInfo.endorseeNo;
                                txListItem.acceptIdNo = signedPayload.endorseeInfo.endorseeIdNo;
                            }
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
                            // BUGFIX: this block used to read depositCheckInfo.holderinfo (lowercase,
                            // API01.DepositCheckInfo's casing) and .holderAcctInfo (API01.HolderInfo's
                            // field name) - copy-pasted from ECheckTransferRequest<T>.ToTxListItem in
                            // API1.cs without adapting to this method's own depositCheckInfo, which is
                            // request.TransData.depositCheckInfo (now DepositCheckInfoDepAccount, API02-
                            // shaped: holderInfo capitalized, and holderAcctNo instead of holderAcctInfo).
                            var depositCheckInfo = request.TransData.depositCheckInfo;
                            txListItem.acceptBkCod = depositCheckInfo.holderInfo.holderBkCod;
                            txListItem.acceptAcctInfo = depositCheckInfo.holderInfo.holderAcctNo;
                            txListItem.acceptNo = depositCheckInfo.holderInfo.holderNo;
                            txListItem.acceptIdNo = depositCheckInfo.holderInfo.holderName;
                            txListItem.checkNo = VV.checkNo;
                            txListItem.checkD = VV.checkD;
                            txListItem.checkType = VV.checkType;
                            txListItem.payingBkCod = VV.payingBkCod;
                            txListItem.drwrAcctNo = VV.drwrAcctNo;
                        }
                        break;
                }

                // memoList/comment are also NOT NULL columns on TxListItem that nothing above ever
                // populates - same fix as API1.cs's ToTxListItem.
                txListItem.memoList ??= " ";
                txListItem.comment ??= " ";

                return txListItem;
            }
            catch (Exception ex)
            {
                // Previously: silently returned null here - see the identical fix applied to
                // ECheckTransferRequest<T>.ToTxListItem in API1.cs for why that's wrong (every caller
                // dereferences the result with no null-check). Rethrow wrapped instead.
                throw new InvalidOperationException($"ToTxListItem 失敗 (txType={request?.txType}): {ex.Message}", ex);
            }
        }


    }
    /// <summary>
    /// 帳號確認及存入託收 API 回應訊息格式[cite: 5]
    /// </summary>
    public class DepAccountResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
    {
        ///// <summary> 同請求訊息的發送行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "發送行代號")]
        //[JsonProperty("sourceID")]
        //[JsonPropertyName("sourceID")]
        //public string sourceID { get; set; } //[cite: 5]

        ///// <summary> 同請求訊息的目的行代號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "目的行代號")]
        //[JsonProperty("destID")]
        //[JsonPropertyName("destID")]
        //public string destID { get; set; } //[cite: 5]

        ///// <summary> 同請求訊息的系統交易編號 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(7, MinimumLength = 7)]
        //[Display(Name = "系統交易編號")]
        //[JsonProperty("seqNo")]
        //[JsonPropertyName("seqNo")]
        //public string seqNo { get; set; } //[cite: 5]

        ///// <summary> 同請求訊息的交易日期時間 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(14, MinimumLength = 14)]
        //[Display(Name = "交易日期時間")]
        //[JsonProperty("txDateTime")]
        //[JsonPropertyName("txDateTime")]
        //public string txDateTime { get; set; } //[cite: 5]

        ///// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(4, MinimumLength = 4)]
        //[Display(Name = "回應代碼")]
        //[JsonProperty("rCode")]
        //[JsonPropertyName("rCode")]
        //public string rCode { get; set; } //[cite: 5]

        ///// <summary> 回應代碼的中文訊息說明 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(300)]
        //[Display(Name = "回應代碼說明")]
        //[JsonProperty("rCodeDesc")]
        //[JsonPropertyName("rCodeDesc")]
        //public string rCodeDesc { get; set; } //[cite: 5]
    }

    #endregion

    #region 2. 核心交易內容模型 (TransData 區段)

    /// <summary>
    /// JSON 格式交易資料內容[cite: 5]
    /// </summary>
    public class TransData : NIECheckCommon.Models.ECheckModelsG.TransData<UserUnsignedData>
    {
        /// <summary> 發票人的電子支票簽發資訊 (txType='01'時必要) </summary>
        // Overrides (hides) the base TransData<T>.userSignedInfo with the depAccount-only
        // UserSignedInfoDepAccount type (declared above, after UserSignedInfo) instead of the
        // shared ECheck.Models.API02.UserSignedInfo - see UserSignedInfoDepAccount's own comment
        // for why UserSignedInfo itself cannot be changed directly.
        [Display(Name = "發票人電子支票簽發資訊")]
        [JsonProperty("userSignedInfo")]
        [JsonPropertyName("userSignedInfo")]
        public new UserSignedInfoDepAccount userSignedInfo { get; set; } //[cite: 5]

        /// <summary> 背書人的電子支票背書資訊 (txType='02'時必要) </summary>
        // Overrides (hides) the base TransData<T>.endorserSignedInfo (and depAccount's own,
        // now-unused shared-typed inherited slot) with the depAccount-only
        // EndorseSignedInfoDepAccount type (declared above) - see that class's own comment for
        // why EndorseSignedInfo itself cannot be changed directly.
        [Display(Name = "背書人電子支票背書資訊")]
        [JsonProperty("endorserSignedInfo")]
        [JsonPropertyName("endorserSignedInfo")]
        public new EndorseSignedInfoDepAccount endorserSignedInfo { get; set; } //[cite: 5]

        /// <summary> 改存電子支票資訊區塊 (txType='03'時必要) </summary>
        // Overrides (hides) the base TransData<T>.depositCheckInfo (API01.DepositCheckInfo)
        // with the depAccount-only DepositCheckInfoDepAccount type (declared above) instead of
        // the shared ECheck.Models.API02.DepositCheckInfo - see that class's own comment for
        // why DepositCheckInfo itself cannot be changed directly.
        [Display(Name = "改存電子支票資訊")]
        [JsonProperty("depositCheckInfo")]
        [JsonPropertyName("depositCheckInfo")]
        public new DepositCheckInfoDepAccount depositCheckInfo { get; set; } //[cite: 5]

        /// <summary> 退回的電子支票資訊 (txType='04'時必要) </summary>
        [Display(Name = "退回的電子支票資訊")]
        [JsonProperty("returnCheckInfo")]
        [JsonPropertyName("returnCheckInfo")]
        public ReturnCheckInfo returnCheckInfo { get; set; } //[cite: 5]

        /// <summary> 交易中無需簽章與加密之常規檢核欄位 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[Display(Name = "無需簽章與加密欄位")]
        //[JsonProperty("userUnsignedData")]
        //[JsonPropertyName("userUnsignedData")]
        //public UserUnsignedData userUnsignedData { get; set; } //[cite: 5]
    }

    /// <summary>
    /// 電子支票基本資訊共用結構[cite: 5]
    /// </summary>
    public class CheckBaseInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }
        /// <summary> 支票號碼 (前2位英文字軌 + 後7位數字) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "{0}固定為 9 碼")]
        [RegularExpression(@"^[A-Z]{2}\d{7}$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "支票號碼")]
        [JsonProperty("checkNo")]
        [JsonPropertyName("checkNo")]
        public string checkNo { get; set; } //[cite: 5]

        /// <summary> 支票票載發票日，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}必須為 8 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; } //[cite: 5]

        /// <summary> 幣別代號，固定使用 "TWD" 台幣 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression(@"^TWD$", ErrorMessage = "{0}固定使用 'TWD'")]
        [Display(Name = "幣別代號")]
        [JsonProperty("currCod")]
        [JsonPropertyName("currCod")]
        public string currCod { get; set; } = "TWD"; //[cite: 5]

        /// <summary> 支票金額 (整數，單位：元) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Range(1, 9999999999, ErrorMessage = "{0}金額超出範圍")]
        [Display(Name = "金額")]
        [JsonProperty("amt")]
        [JsonPropertyName("amt")]
        public long amt { get; set; } //[cite: 5]

        /// <summary> 支票種類 (61:電子支票, 62:電子本行支票) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(61|62)$", ErrorMessage = "{0}必須為 '61' 或 '62'")]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; } //[cite: 5]

        /// <summary> 付款行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; } //[cite: 5]

        /// <summary> 發票人於付款行開立之支票存款帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [RegularExpression(@"^\d{1,9}$")]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; } //[cite: 5]
    }

    #endregion

    #region 3. 簽章與 Payload 內部區塊模型

    // --- 3.1 發票人簽章區塊 (UserSignedInfo) ---
    /// <summary> 發票人的支票簽章內容[cite: 5] </summary>
    public class UserSignedInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人簽章內容(Payload)")]
        [JsonProperty("signedPayload")]
        [JsonPropertyName("signedPayload")]
        public UserSignedSignaturePayload signedPayload { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人的PKCS#7簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string userSignedSignature { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人的PKCS#7簽章內的簽章值")]
        [JsonProperty("userSigndValue")]
        [JsonPropertyName("userSigndValue")]
        public string userSigndValue { get; set; } //[cite: 5]
    }

    // DepAccount-only sibling of UserSignedInfo above - same shape, but userSigndValue is
    // no longer [Required] (V4: userSignedInfo.userSigndValue required -> deleted).
    // Kept as its own class instead of removing [Required] directly on UserSignedInfo,
    // because UserSignedInfo is inherited by MapEx.UserSignedInfo (a DB entity - EF Core
    // infers NOT NULL columns from [Required]) and is also used by depECheck and the other
    // 12 APIs that share the generic TransData<T> base via ToUserSignedInfo() - changing it
    // directly would affect that unrelated DB schema and validation behavior.
    public class UserSignedInfoDepAccount
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人簽章內容(Payload)")]
        [JsonProperty("signedPayload")]
        [JsonPropertyName("signedPayload")]
        public UserSignedSignaturePayload signedPayload { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人的PKCS#7簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string userSignedSignature { get; set; } //[cite: 5]

        // V4: no longer required (no [Required] here).
        [Display(Name = "發票人的PKCS#7簽章內的簽章值")]
        [JsonProperty("userSigndValue")]
        [JsonPropertyName("userSigndValue")]
        public string? userSigndValue { get; set; } //[cite: 5]
    }

    public class UserSignedSignaturePayload
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } //[cite: 5]

        [Required]
        [JsonProperty("payeeInfo")]
        [JsonPropertyName("payeeInfo")]
        public PayeeInfo payeeInfo { get; set; } //[cite: 5]
    }

    /// <summary> 執票人(收款人)帳戶與身分明細資料[cite: 5] </summary>
    public class PayeeInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$")]
        [Display(Name = "提示行代號")]
        [JsonProperty("payeeBkCod")]
        [JsonPropertyName("payeeBkCod")]
        public string payeeBkCod { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "執票人帳號")]
        [JsonProperty("payeeAcctInfo")]
        [JsonPropertyName("payeeAcctInfo")]
        public string payeeAcctInfo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(01|02|03|04)$")]
        [Display(Name = "執票人身分識別代碼")]
        [JsonProperty("payeeNo")]
        [JsonPropertyName("payeeNo")]
        public string payeeNo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "執票人身份資訊")]
        [JsonProperty("payeeIdNo")]
        [JsonPropertyName("payeeIdNo")]
        public string payeeIdNo { get; set; } //[cite: 5]
    }

    // --- 3.2 背書人簽章區塊 (EndorseSignedInfo) ---
    /// <summary> 背書人的支票簽章內容[cite: 5] </summary>
    public class EndorseSignedInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "背書人簽章內容(Payload)")]
        [JsonProperty("signedPayload")]
        [JsonPropertyName("signedPayload")]
        public EndorserSignedSignaturePayload signedPayload { get; set; } //[cite: 5]

        // Nullable, not [Required]: unlike UsrSigndCheck's own UserSignedInfo.userSignedSignature
        // (the ORIGINAL issuance signing), this field on EndorseSignedInfo is the issuer's PKCS#7 at
        // the time of a *subsequent endorsement* - and EndorseSignedCheck (背書轉讓) never asks the
        // client for it (only endorserSignedSignature, the current endorser's own signature, is
        // validated as required there); DepAccount even explicitly nulls this field out when
        // forwarding an endorsement to another bank. Keeping [Required]/NOT NULL here meant every
        // endorsement save failed with "Cannot insert NULL value into column 'userSignedSignature'".
        [Display(Name = "發票人的PKCS#7簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string? userSignedSignature { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "背書人的PKCS#7簽章")]
        [JsonProperty("endorserSignedSignature")]
        [JsonPropertyName("endorserSignedSignature")]
        public string endorserSignedSignature { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "前一手的PKCS#7簽章內的簽章值")]
        [JsonProperty("exUserSigndValue")]
        [JsonPropertyName("exUserSigndValue")]
        public string exUserSigndValue { get; set; } //[cite: 5]
    }

    // DepAccount-only sibling of EndorseSignedInfo above - same shape, but exUserSigndValue
    // is no longer [Required] (V4: endorserSignedInfo.exUserSigndValue required -> deleted).
    // NOT the same field as EndorserSignedSignaturePayload.exUserSignValue below (note the
    // different spelling: "Signd" vs "Sign") - that nested payload field is retained as-is,
    // this is only the outer wrapper's server-derived signature value (see Request.cs:
    // endorseSignedInfo.exUserSigndValue = userEndorserSignedSignaturePayload?.exUserSignValue).
    // Kept as its own class instead of removing [Required] directly on EndorseSignedInfo,
    // because EndorseSignedInfo is inherited by MapEx.EndorseSignedInfo (a DB entity - EF Core
    // infers NOT NULL columns from [Required]) and is also used by depECheck's own
    // EndorseSignedCheck (背書轉讓) flow via the shared TransData<T> base's
    // ToEndorseSignedInfo() - changing it directly would affect that unrelated DB schema and
    // validation behavior.
    public class EndorseSignedInfoDepAccount
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "背書人簽章內容(Payload)")]
        [JsonProperty("signedPayload")]
        [JsonPropertyName("signedPayload")]
        public EndorserSignedSignaturePayload signedPayload { get; set; } //[cite: 5]

        [Display(Name = "發票人的PKCS#7簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string? userSignedSignature { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "背書人的PKCS#7簽章")]
        [JsonProperty("endorserSignedSignature")]
        [JsonPropertyName("endorserSignedSignature")]
        public string endorserSignedSignature { get; set; } //[cite: 5]

        // V4: no longer required (no [Required] here).
        [Display(Name = "前一手的PKCS#7簽章內的簽章值")]
        [JsonProperty("exUserSigndValue")]
        [JsonPropertyName("exUserSigndValue")]
        public string? exUserSigndValue { get; set; } //[cite: 5]
    }

    public class EndorserSignedSignaturePayload
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } //[cite: 5]

        [Required]
        [JsonProperty("endorserInfo")]
        [JsonPropertyName("endorserInfo")]
        public EndorserInfo endorserInfo { get; set; } //[cite: 5]

        [Required]
        [JsonProperty("endorseeInfo")]
        [JsonPropertyName("endorseeInfo")]
        public EndorseeInfo endorseeInfo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "前手簽章值")]
        [JsonProperty("exUserSignValue")]
        [JsonPropertyName("exUserSignValue")]
        public string exUserSignValue { get; set; } //[cite: 5]
    }

    /// <summary> 背書轉讓發動方(背書人)資訊 </summary>
    public class EndorserInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "背書人戶名")]
        [JsonProperty("endorserName")]
        [JsonPropertyName("endorserName")]
        public string endorserName { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$")]
        [Display(Name = "背書人銀行代號")]
        [JsonProperty("endorserBank")]
        [JsonPropertyName("endorserBank")]
        public string endorserBank { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "背書人往來帳號")]
        [JsonProperty("endorserAcct")]
        [JsonPropertyName("endorserAcct")]
        public string endorserAcct { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$")]
        [Display(Name = "轉讓日期")]
        [JsonProperty("trnsfDate")]
        [JsonPropertyName("trnsfDate")]
        public string trnsfDate { get; set; } //[cite: 5]
    }

    /// <summary> 背書轉讓收受方(被背書人)資訊 </summary>
    public class EndorseeInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "被背書人銀行代號")]
        [JsonProperty("endorseeBkCod")]
        [JsonPropertyName("endorseeBkCod")]
        public string endorseeBkCod { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [Display(Name = "被背書人帳號")]
        [JsonProperty("endorseeAcctInfo")]
        [JsonPropertyName("endorseeAcctInfo")]
        public string endorseeAcctInfo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(01|02|03|04)$")]
        [Display(Name = "被背書人身分識別代碼")]
        [JsonProperty("endorseeNo")]
        [JsonPropertyName("endorseeNo")]
        public string endorseeNo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 4)]
        [Display(Name = "被背書人身份資訊")]
        [JsonProperty("endorseeIdNo")]
        [JsonPropertyName("endorseeIdNo")]
        public string endorseeIdNo { get; set; } //[cite: 5]
    }

    // --- 3.3 改存電子支票資訊 (DepositCheckInfo) ---
    /// <summary> 改存交易明細內容結構[cite: 5] </summary>
    public class DepositCheckInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } //[cite: 5]

        [Display(Name = "改存執票人資訊")]
        [JsonProperty("holderInfo")]
        [JsonPropertyName("holderInfo")]
        public HolderInfo holderInfo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人的PKCS#7簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string userSignedSignature { get; set; } //[cite: 5]

        [Display(Name = "前一手背書人的PKCS#7 簽章")]
        [JsonProperty("endorserSignedSignature")]
        [JsonPropertyName("endorserSignedSignature")]
        public string endorserSignedSignature { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "前一手的PKCS#7簽章內的簽章值")]
        [JsonProperty("exUserSigndValue")]
        [JsonPropertyName("exUserSigndValue")]
        public string exUserSigndValue { get; set; } //[cite: 5]
    }

    // DepAccount-only sibling of DepositCheckInfo above - same shape, but exUserSigndValue is
    // no longer [Required] (V4: depositCheckInfo.exUserSigndValue required -> deleted). Kept
    // as its own class instead of removing [Required] directly on DepositCheckInfo, because
    // DepositCheckInfo is inherited by MapEx.DepositCheckInfo (a DB entity - EF Core infers
    // NOT NULL columns from [Required]), and that same DB entity is also populated from
    // depECheck's own (API01, no signature fields at all) DepositCheckInfo on the shared
    // TransData<T> base - changing DepositCheckInfo directly would affect that unrelated DB
    // schema.
    public class DepositCheckInfoDepAccount
    {
        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } //[cite: 5]

        [Display(Name = "改存執票人資訊")]
        [JsonProperty("holderInfo")]
        [JsonPropertyName("holderInfo")]
        public HolderInfo holderInfo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人的PKCS#7簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string userSignedSignature { get; set; } //[cite: 5]

        [Display(Name = "前一手背書人的PKCS#7 簽章")]
        [JsonProperty("endorserSignedSignature")]
        [JsonPropertyName("endorserSignedSignature")]
        public string endorserSignedSignature { get; set; } //[cite: 5]

        // V4: no longer required (no [Required] here).
        [Display(Name = "前一手的PKCS#7簽章內的簽章值")]
        [JsonProperty("exUserSigndValue")]
        [JsonPropertyName("exUserSigndValue")]
        public string? exUserSigndValue { get; set; } //[cite: 5]
    }

    /// <summary> 改存交易之執票人帳戶明細資料 </summary>
    public class HolderInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "改存交易執票人之完整帳號戶名")]
        [JsonProperty("holderName")]
        [JsonPropertyName("holderName")]
        public string holderName { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "改存交易執票人統編(或身分證)")]
        [JsonProperty("holderNo")]
        [JsonPropertyName("holderNo")]
        public string holderNo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "改存交易銀行代號")]
        [JsonProperty("holderBkCod")]
        [JsonPropertyName("holderBkCod")]
        public string holderBkCod { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [RegularExpression(@"^\d{16}$")]
        [Display(Name = "改存交易執票人帳號")]
        [JsonProperty("holderAcctNo")]
        [JsonPropertyName("holderAcctNo")]
        public string holderAcctNo { get; set; } //[cite: 5]
    }

    // --- 3.4 退回電子支票資訊 (ReturnCheckInfo) ---
    /// <summary> 退回存入的交易內容[cite: 5] </summary>
    public class ReturnCheckInfo
    {
        [Required]
        [JsonProperty("checkBaseInfo")]
        [JsonPropertyName("checkBaseInfo")]
        public CheckBaseInfo checkBaseInfo { get; set; } //[cite: 5]

        [Display(Name = "前手(存入)資訊")]
        [JsonProperty("returnInfo")]
        [JsonPropertyName("returnInfo")]
        public ReturnInfo returnInfo { get; set; } //[cite: 5]
    }

    /// <summary>
    /// 前手(存入)資訊。
    /// </summary>
    /// <remarks>
    /// V4 Phase 3 R5（作業規則異動）：刪除「執票行應帶前手帳號」的要求——前手帳號改由
    /// 帳號確認及存入託收（depAccount txType="04"）本身的處理流程確認，不再要求執票行
    /// 在「退回」申請時一併提供前手銀行代號/帳號。因此 <see cref="returnBank"/>／
    /// <see cref="returnAcct"/> 由必要欄位改為選填（移除 [Required]，型別改為可為 null），
    /// 僅作為銀行端如仍想傳入時的輔助資訊保留；平台端現有程式碼（IssueController 的
    /// 「退回」處理、CheckDBMapEx.rollback()）本來就沒有讀取這兩個欄位做任何判斷，
    /// 改為選填不影響既有邏輯。
    /// </remarks>
    public class ReturnInfo
    {
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "前手銀行代號")]
        [JsonProperty("returnBank")]
        [JsonPropertyName("returnBank")]
        public string? returnBank { get; set; } //[cite: 5]

        [StringLength(16, MinimumLength = 16)]
        [Display(Name = "前手之銀行往來帳號")]
        [JsonProperty("returnAcct")]
        [JsonPropertyName("returnAcct")]
        public string? returnAcct { get; set; } //[cite: 5]
    }

    #endregion

    #region 4. 非簽章常規檢核區塊模型 (UserUnsignedData)

    /// <summary> 交易中免簽章部分之常規支票內容外層[cite: 5] </summary>
    public class UserUnsignedData
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        /// <summary> 支票詳細規格資料項目 </summary>
        [Required]
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public CheckInfo checkInfo { get; set; } //[cite: 5]

        /// <summary> 背書歷程資訊 (txType="02"或"03"時必要) </summary>
        [JsonProperty("endorsement")]
        [JsonPropertyName("endorsement")]
        public List<EndorsementHistory> endorsement { get; set; } //[cite: 5]

        /// <summary> 政府採購網押標金用途專屬資料 </summary>
        [JsonProperty("bonds")]
        [JsonPropertyName("bonds")]
        public Bonds bonds { get; set; } //[cite: 5]

        /// <summary> 執票人所需之對帳及銷帳單據資料陣列 </summary>
        [JsonProperty("proofs")]
        [JsonPropertyName("proofs")]
        public List<Proof> proofs { get; set; } //[cite: 5]

        /// <summary> 一般用途本行支票(checkType='62')跨機構平台專用資訊 </summary>
        [JsonProperty("bankCheck")]
        [JsonPropertyName("bankCheck")]
        public BankCheck bankCheck { get; set; } //[cite: 5]

        /// <summary> 補充記載資訊 (如假處分退票記載) </summary>
        [StringLength(235, MinimumLength = 1)]
        [Display(Name = "補充記載資訊")]
        [JsonProperty("memoList")]
        [JsonPropertyName("memoList")]
        public string memoList { get; set; } //[cite: 5]

        /// <summary> 附言欄 </summary>
        [StringLength(80)]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")]
        public string comment { get; set; } = "n/a"; //[cite: 5]

        /// <summary> 發票人/背書人/改存人執行交易時使用的IP位址 (非必要) </summary>
        [StringLength(15, MinimumLength = 8)]
        [Display(Name = "操作者 IP")]
        [JsonProperty("client_ip")]
        [JsonPropertyName("client_ip")]
        public string client_ip { get; set; } //[cite: 5]
    }

    /// <summary> 免簽章常規支票細部資訊欄位 </summary>
    public class CheckInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required]
        [Display(Name = "是否禁止背書轉讓")]
        [JsonProperty("payeeOnly")]
        [JsonPropertyName("payeeOnly")]
        public bool payeeOnly { get; set; } = false; //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(5, MinimumLength = 5)]
        [Display(Name = "付款地")]
        [JsonProperty("payingPlace")]
        [JsonPropertyName("payingPlace")]
        public string payingPlace { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "付款行名稱")]
        [JsonProperty("payingBkName")]
        [JsonPropertyName("payingBkName")]
        public string payingBkName { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(20, MinimumLength = 8)]
        [Display(Name = "付款行電話")]
        [JsonProperty("payingBkTel")]
        [JsonPropertyName("payingBkTel")]
        public string payingBkTel { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "發票人戶名")]
        [JsonProperty("drwr")]
        [JsonPropertyName("drwr")]
        public string drwr { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(5, MinimumLength = 5)]
        [Display(Name = "發票地")]
        [JsonProperty("drwrPlace")]
        [JsonPropertyName("drwrPlace")]
        public string drwrPlace { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "執票人遮罩戶名")]
        [JsonProperty("maskName")]
        [JsonPropertyName("maskName")]
        public string maskName { get; set; } //[cite: 5]
    }

    /// <summary> 背書歷程物件 (存放於 Endorsement Array)[cite: 5] </summary>
    public class EndorsementHistory
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        // ✅ System.Text.Json 隱藏
        [System.Text.Json.Serialization.JsonIgnore]
        // ✅ Newtonsoft.Json 隱藏
        [Newtonsoft.Json.JsonIgnore]
        // ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "轉讓歷程日期")]
        [JsonProperty("trnsfDate")]
        [JsonPropertyName("trnsfDate")]
        public string trnsfDate { get; set; } //[cite: 5]

        [Required]
        [JsonProperty("endorserInfo")]
        [JsonPropertyName("endorserInfo")]
        public HistoryEndorserInfo endorserInfo { get; set; } //[cite: 5]

        [Required]
        [JsonProperty("endorseeInfo")]
        [JsonPropertyName("endorseeInfo")]
        public HistoryEndorseeInfo endorseeInfo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "發票人的簽章值")]
        [JsonProperty("userSigValue")]
        [JsonPropertyName("userSigValue")]
        public string userSigValue { get; set; } //[cite: 5]

        /// <summary>
        /// 這一筆背書當時，支票是否已被標記「禁止背書轉讓」。
        /// </summary>
        /// <remarks>
        /// V4 Phase 0 第 6 項／Phase 3 R4：原本「禁止背書轉讓」只在支票層級（<see
        /// cref="CheckInfo.payeeOnly"/>）判斷，V4 新增於每一手背書歷程逐筆記載這個值
        /// （必要 Boolean，預設 false），用來之後判斷禁止背書轉讓是由發票人或哪一手背書人設定，
        /// 以認定追索責任（P.79）。
        /// <para>
        /// <strong>已知限制：</strong>目前背書轉讓 API（API1.cs 的 EndorserInfo／
        /// EndorseSignedCheck）並沒有讓「中間背書人」在轉讓時自行輸入新的 payeeOnly 值的欄位——
        /// 禁止背書轉讓目前只能由發票人在簽發（txType="01"）時透過 <see cref="CheckInfo.payeeOnly"/>
        /// 設定一次。因此這裡實際寫入的值，目前永遠是「寫入這筆背書歷程當下，支票既有的
        /// checkInfo.payeeOnly」原樣快照，並不是某一手背書人當場新設定的值。這只完成了規格要求的
        /// 「逐筆記載」部分；若要完整支援「哪一手背書人設定」，需要在背書轉讓 API 新增對應輸入欄位，
        /// 是比這裡更大的異動，尚未實作，待確認是否需要。
        /// </para>
        /// </remarks>
        [Required]
        [Display(Name = "是否禁止背書轉讓")]
        [JsonProperty("payeeOnly")]
        [JsonPropertyName("payeeOnly")]
        public bool payeeOnly { get; set; } = false;
    }

    /// <summary> 背書歷程內之背書人資訊[cite: 5] </summary>
    public class HistoryEndorserInfo
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "背書人戶名")]
        [JsonProperty("endorserName")]
        [JsonPropertyName("endorserName")]
        public string endorserName { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "背書人銀行代號")]
        [JsonProperty("endorserBank")]
        [JsonPropertyName("endorserBank")]
        public string endorserBank { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [Display(Name = "背書人之銀行往來帳號")]
        [JsonProperty("endorserAcct")]
        [JsonPropertyName("endorserAcct")]
        public string endorserAcct { get; set; } //[cite: 5]
    }

    /// <summary> 背書歷程內之被背書人資訊[cite: 5] </summary>
    public class HistoryEndorseeInfo
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [Display(Name = "被背書人銀行代號")]
        [JsonProperty("endorseeBkCod")]
        [JsonPropertyName("endorseeBkCod")]
        public string endorseeBkCod { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16, MinimumLength = 16)]
        [Display(Name = "被背書人帳號")]
        [JsonProperty("endorseeAcctInfo")]
        [JsonPropertyName("endorseeAcctInfo")]
        public string endorseeAcctInfo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068, MinimumLength = 1)]
        [Display(Name = "執票人遮罩戶名")]
        [JsonProperty("maskName")]
        [JsonPropertyName("maskName")]
        public string maskName { get; set; } //[cite: 5]

        // Nullable: unlike its siblings in this class (endorseeBkCod/endorseeAcctInfo/maskName,
        // all [Required]), this one has no [Required] - it's a memo only filled in when the
        // endorsee has a return/rejection (被背書人發生退回之備註). But the plain, non-nullable `string` type
        // still made EF Core's NRT-aware convention mark the DB column NOT NULL, so every
        // HistoryEndorseeInfo save failed since callers never set it (nothing to set, when no
        // return has happened). string? matches what [Required]'s absence already signals.
        [StringLength(100)]
        [Display(Name = "被背書人發生退回之備註")]
        [JsonProperty("endorseeMemo")]
        [JsonPropertyName("endorseeMemo")]
        public string? endorseeMemo { get; set; } //[cite: 5]
    }

    /// <summary>
    /// 押標金用途本行支票專屬資料欄位[cite: 5]
    /// </summary>
    public class Bonds
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }


        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(30)]
        [Display(Name = "標案案號")]
        [JsonProperty("tender")]
        [JsonPropertyName("tender")]
        public string tender { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(30)]
        [Display(Name = "招標機關代碼")]
        [JsonProperty("tenderingCode")]
        [JsonPropertyName("tenderingCode")]
        public string tenderingCode { get; set; } //[cite: 5]

        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "招標機關統一編號")]
        [JsonProperty("tenderingID")]
        [JsonPropertyName("tenderingID")]
        public string tenderingID { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2)]
        [Display(Name = "招標傳輸次數")]
        [JsonProperty("tenderNo")]
        [JsonPropertyName("tenderNo")]
        public string tenderNo { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "投標廠商統一編號")]
        [JsonProperty("bidders")]
        [JsonPropertyName("bidders")]
        public string bidders { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80)]
        [Display(Name = "投標廠商名稱")]
        [JsonProperty("biddersName")]
        [JsonPropertyName("biddersName")]
        public string biddersName { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(16)]
        [Display(Name = "投標廠商入帳帳號")]
        [JsonProperty("biddersAccount")]
        [JsonPropertyName("biddersAccount")]
        public string biddersAccount { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "申購者統編/身分證")]
        [JsonProperty("applicationID")]
        [JsonPropertyName("applicationID")]
        public string applicationID { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068)]
        [Display(Name = "申購者姓名")]
        [JsonProperty("applicationName")]
        [JsonPropertyName("applicationName")]
        public string applicationName { get; set; } //[cite: 5]
    }

    /// <summary> 銷帳、對帳單據明細資訊項目[cite: 5] </summary>
    public class Proof
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(80)]
        [Display(Name = "單據名稱")]
        [JsonProperty("proofName")]
        [JsonPropertyName("proofName")]
        public string proofName { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(50)]
        [Display(Name = "單據號碼/銷帳編號")]
        [JsonProperty("proofNumber")]
        [JsonPropertyName("proofNumber")]
        public string proofNumber { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "單據日期")]
        [JsonProperty("proofDate")]
        [JsonPropertyName("proofDate")]
        public string proofDate { get; set; } //[cite: 5]

        [Display(Name = "單據附件檔案")]
        [JsonProperty("attachFile")]
        [JsonPropertyName("attachFile")]
        public string attachFile { get; set; } //[cite: 5]
    }

    /// <summary>
    /// 一般用途本行支票跨機構平台傳送資訊[cite: 5]
    /// </summary>
    public class BankCheck
    {
        //// ✅ System.Text.Json 隱藏
        //[System.Text.Json.Serialization.JsonIgnore]
        //// ✅ Newtonsoft.Json 隱藏
        //[Newtonsoft.Json.JsonIgnore]
        //// ✅ EF Core 仍可識別為 PK（不受 JsonIgnore 影響）
        //public Int64 Id { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(1068)]
        [Display(Name = "申購者姓名")]
        [JsonProperty("applicationName")]
        [JsonPropertyName("applicationName")]
        public string applicationName { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "申購者統編/身分證")]
        [JsonProperty("applicationID")]
        [JsonPropertyName("applicationID")]
        public string applicationID { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "申購目的及用途代碼")]
        [JsonProperty("applicationPurpCod")]
        [JsonPropertyName("applicationPurpCod")]
        public string applicationPurpCod { get; set; } //[cite: 5]

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(200)]
        [Display(Name = "申購目的及用途說明")]
        [JsonProperty("applicationPurpDesc")]
        [JsonPropertyName("applicationPurpDesc")]
        public string applicationPurpDesc { get; set; } //[cite: 5]
    }

    #endregion
}