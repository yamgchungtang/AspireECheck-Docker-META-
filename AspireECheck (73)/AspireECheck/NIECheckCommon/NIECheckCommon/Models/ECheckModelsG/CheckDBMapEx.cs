using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json.Serialization;
using JsonIgnoreAttribute = System.Text.Json.Serialization.JsonIgnoreAttribute;


namespace NIECheckCommon.Models.ECheckModelsG.MapEx
{
    // ════════════════════════════════════════════════════════════════════
    // CheckDBEx 聚合根
    // 繼承鏈：CheckDBEx → CheckDBExEx → CheckDBExExEx
    // 策略：全部獨立資料表，不使用 OwnsOne
    // ════════════════════════════════════════════════════════════════════

    [Index("payingBkCod", Name = "IX_CheckDBEx_PayingBkCod")]
    [Index("drwrAcctNo", Name = "IX_CheckDBEx_DrwrAcctNo")]
    [Index("checkNo", Name = "IX_CheckDBEx_CheckNo")]
    public class CheckDBEx : CheckDBExEx
    {
        public Int64 Id { get; set; }

        /// <summary> 兌付狀態 "01"=not presented / "02"=presented </summary>
        [Required]
        [StringLength(10, MinimumLength = 1)]
        [Display(Name = "兌付狀態")]
        public string paidstatus { get; set; } = "01";

        /// <summary> 報表對帳營業日期，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } = DateTimeOffset.Now.ToString("yyyyMMdd");

        /// <summary> 提示交換日 (txType="07" 且 rCode="0000" 時必要) </summary>
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "提示交換日")]
        [JsonProperty("prsnClrgD")]
        [JsonPropertyName("prsnClrgD")]
        public string prsnClrgD { get; set; } = "99999999";

        /// <summary> 支票狀態 </summary>
        [StringLength(120)]
        [Display(Name = "支票狀態")]
        [JsonProperty("checkStatus")]
        [JsonPropertyName("checkStatus")]
        public string checkStatus { get; set; } = "Pending";

        /// <summary>
        /// P4 tracking (電子支票OpenAPI介接規格說明書銀行版 肆-二-(一)-1-D「P4發生及解除」): timestamp when
        /// this record entered a "...等待確認" (awaiting P3 result-notification) status, i.e. when this bank
        /// replied HTTP Response 2 = success. Null once resolved (P3 arrived, or the record never entered
        /// that state). PendingConfirmationScheduler uses this to find records that have been waiting past
        /// their 30-second window and proactively send HTTP Request 4 (QryTxResult) per spec.
        /// </summary>
        public DateTimeOffset? p3PendingSince { get; set; }

        /// <summary>
        /// Last time a P4 (QryTxResult) query was sent for this record - lets the sweep job avoid
        /// re-querying on every tick while a previous query is still outstanding.
        /// </summary>
        public DateTimeOffset? lastP4QueryAt { get; set; }

        /// <summary>
        /// seqNo/sourceID/txDateTime of the original P2 request that put this record into "等待確認".
        /// Needed to populate a later P4 (QryTxResult) request's orgSeqNo/orgSourceID/orgTxDateTime, since
        /// the original in-memory HTTP request is long gone by the time the sweep job runs.
        /// </summary>
        public string? orgSeqNo { get; set; }
        public string? orgSourceID { get; set; }
        public string? orgTxDateTime { get; set; }

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        // 修正：原本只檢查最外層的 depositCheckInfo／endorseSignedInfo／userSignedInfo 是否為
        // null，但實際取值時又多穿過一到兩層（holderInfo、signedPayload、endorseeInfo／payeeInfo）。
        // 外層非 null 不保證中間這些巢狀屬性也非 null，改成全程用 ?. 串接，任何一層是 null
        // 就自然退回 ""，不會丟 NullReferenceException。
        public string getPayeeBankCod()
        {
            return depositCheckInfo?.holderInfo?.holderBkCod
                ?? endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeBkCod
                ?? userSignedInfo?.signedPayload?.payeeInfo?.payeeBkCod
                ?? "";
        }

        public string getPayeeAccount()
        {
            return depositCheckInfo?.holderInfo?.holderAcctNo
                ?? endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeAcctInfo
                ?? userSignedInfo?.signedPayload?.payeeInfo?.payeeAcctInfo
                ?? "";
        }


        public bool? comparePayeeNo(string newPayeeName, string newIdNo)
        {
            //return depositCheckInfo?.holderInfo?.holderAcctNo
            //    ?? endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeAcctInfo
            //    ?? userSignedInfo?.signedPayload?.payeeInfo?.payeeAcctInfo
            //    ?? "";

            //var a1 = endorseSignedInfo?.signedPayload?.endorseeInfo.endorseeIdNo
            //    ?? userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo
            //    ?? "";


            if (depositCheckInfo != null)
            {
                var r = depositCheckInfo?.holderInfo?.holderName == newPayeeName &&
                 depositCheckInfo?.holderInfo?.holderNo == newIdNo;
                return r;
            }
            else if (endorseSignedInfo != null)
            {
                if (endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeNo == "05")
                {
                    var r = (endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeIdNo.Contains(newPayeeName));
                    var r1 = (endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeIdNo.Contains(newIdNo));
                    var rrr = r & r1;
                    return rrr;
                }
                else if (endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeNo == "06")
                {
                    var r = (endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeIdNo.Contains(newPayeeName));
                    var r1 = (endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeIdNo.Contains(newIdNo));
                    var rrr = r & r1;
                    return rrr;
                }
                else
                {
                    return false;
                }
            }
            else if (userSignedInfo != null)
            {
                if (userSignedInfo?.signedPayload?.payeeInfo?.payeeNo == "05")
                {
                    var r = userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo.Contains(newPayeeName);
                    var r1 = userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo.Contains(newIdNo);
                    var rrr = r & r1;
                    return rrr;
                }
                else if (userSignedInfo?.signedPayload?.payeeInfo?.payeeNo == "06")
                {
                    var r = userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo.Contains(newPayeeName);
                    var r1 = userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo.Contains(newIdNo);
                    var rrr = r & r1;
                    return rrr;
                }
                else
                {
                    return false;

                }
            }
            else
            {
                return false;
            }

            //var a1 = depositCheckInfo?.holderInfo?.holderNo
            //    ?? endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeNo
            //    ?? userSignedInfo?.signedPayload?.payeeInfo?.payeeNo
            //    ?? "";

            //var a2 = depositCheckInfo?.holderInfo ?.holderName
            //    ?? endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeIdNo
            //    ?? userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo
            //    ?? "";
            //return a2== payeeNotoCompare;   
        }

        public string rollback(IMapper _mapper)
        {
            // 修正：原本直接用 userUnsignedData.endorsement.Count、
            // endorsement[index].endorseeInfo.endorseeMemo.EndsWith(...)，完全沒有防護；
            // 下面原本就有的「userUnsignedData.endorsement != null」檢查其實已經來不及——
            // 在那之前就已經先把 endorsement 解參考過好幾次了。userUnsignedData 跟
            // endorsement 都宣告成可為 null（例如一張從未被背書過的支票，endorsement
            // 就會是 null），是合理、會實際發生的狀態，不是例外狀況。改成先在最前面
            // 就把 userUnsignedData?.endorsement 讀出來，null 就自然讓 rollCount 停在 0，
            // 走到最後原本就有的 return "02"，不會再丟 NullReferenceException。同時
            // endorseeInfo／endorseeMemo 也用 ?. 串接，任何一筆背書紀錄缺這些欄位也不會爆。
            const string rolledBackMarker = "被背書人退回背書人";
            List<EndorsementHistory>? endorsement = userUnsignedData?.endorsement;
            int rollCount = 0;
            if (endorsement != null)
            {
                for (int index = endorsement.Count - 1; index >= 0; index--)
                {
                    if (endorsement[index].endorseeInfo?.endorseeMemo?.EndsWith(rolledBackMarker) != true) rollCount++;
                }
            }

            if (endorsement != null && rollCount >= 2)
            {
                int index = 0;
                for (index = endorsement.Count - 1; index >= 0; index--)
                {
                    if (endorsement[index].endorseeInfo?.endorseeMemo?.EndsWith(rolledBackMarker) != true) break;
                }
                //var count = endorsement.Count;
                var V = $"{DateTimeOffset.Now.Year}年{DateTimeOffset.Now.Month}月{DateTimeOffset.Now.Day}日被背書人退回背書人";
                if (endorsement[index].endorseeInfo != null)
                    endorsement[index].endorseeInfo.endorseeMemo = V;

                for (index = endorsement.Count - 1; index >= 0; index--)
                {
                    if (endorsement[index].endorseeInfo?.endorseeMemo?.EndsWith(rolledBackMarker) != true) break;
                }

                //var last = endorsement.Last();
                endorseSignedInfo.signedPayload.endorserInfo = _mapper.Map<EndorserInfo>(endorsement[index].endorserInfo);
                endorseSignedInfo.signedPayload.endorseeInfo = _mapper.Map<EndorseeInfo>(endorsement[index].endorseeInfo);
                
                //endorsement.RemoveAt(count-1);
                //count = endorsement.Count;
                //endorsement[index].endorseeInfo.endorseeMemo = V;
                depositCheckInfo = null;
                return "00";
            }
            if (endorsement != null && rollCount == 1)
            {
                if(checkStatus != "退票")
                    return "02"; //"作廢"
                else
                {
                    checkStatus = "贖回";
                    return "01";
                }
            }
            return "02";
        }

    }

    // ── CheckDBExEx：CheckBaseInfo 欄位展平（作為可索引的 DB 欄位）────
    public class CheckDBExEx : CheckDBExExEx
    {
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$")]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [RegularExpression(@"^\d{1,9}$")]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^[A-Z]{2}\d{7}$")]
        [Display(Name = "支票號碼")]
        [JsonProperty("checkNo")]
        [JsonPropertyName("checkNo")]
        public string checkNo { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])$")]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression(@"^TWD$")]
        [Display(Name = "幣別代號")]
        [JsonProperty("currCod")]
        [JsonPropertyName("currCod")]
        public string currCod { get; set; } = "TWD";

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Range(1, 9999999999)]
        [Display(Name = "金額")]
        [JsonProperty("amt")]
        [JsonPropertyName("amt")]
        public long amt { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(61|62)$")]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; }
    }

    // ── CheckDBExExEx：導覽屬性（均指向 Map.* 子類別）──────────────────
    public class CheckDBExExEx
    {
        [Display(Name = "發票人電子支票簽發資訊")]
        [JsonProperty("userSignedInfo")]
        [JsonPropertyName("userSignedInfo")]
        public UserSignedInfo? userSignedInfo { get; set; }

        [Display(Name = "背書人電子支票背書資訊")]
        [JsonProperty("endorseSignedInfo")]
        [JsonPropertyName("endorseSignedInfo")]
        public EndorseSignedInfo? endorseSignedInfo { get; set; }

        [Display(Name = "改存電子支票資訊")]
        [JsonProperty("depositCheckInfo")]
        [JsonPropertyName("depositCheckInfo")]
        public DepositCheckInfo? depositCheckInfo { get; set; }

        [Display(Name = "退回的電子支票資訊")]
        [JsonProperty("returnCheckInfo")]
        [JsonPropertyName("returnCheckInfo")]
        public ReturnCheckInfo? returnCheckInfo { get; set; }

        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public UserUnsignedData? userUnsignedData { get; set; }
    }

    // ════════════════════════════════════════════════════════════════════
    // Level-1：直接隸屬 CheckDBEx
    // ════════════════════════════════════════════════════════════════════

    // ── UserSignedInfo ───────────────────────────────────────────────────
    public class UserSignedInfo : ECheck.Models.API02.UserSignedInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        // FK → CheckDBEx（shadow property，由 OnModelCreating 設定）
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public CheckDBEx? checkDBEx { get; set; }

        // one-to-one → UserSignedSignaturePayload（獨立 table）
        // 覆寫父類別屬性為 Map 子類別型別
        public new UserSignedSignaturePayload? signedPayload { get; set; }
    }

    // ── UserSignedSignaturePayload ───────────────────────────────────────
    public class UserSignedSignaturePayload : ECheck.Models.API02.UserSignedSignaturePayload
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserSignedInfo? userSignedInfo { get; set; }

        // one-to-one → CheckBaseInfoForUserSigned（獨立 table）
        public new CheckBaseInfoForUserSigned? checkBaseInfo { get; set; }

        // one-to-one → PayeeInfo（獨立 table）
        public new PayeeInfo? payeeInfo { get; set; }
    }

    // ── CheckBaseInfoForUserSigned（UserSignedSignaturePayload 專屬）──────
    public class CheckBaseInfoForUserSigned : ECheck.Models.API02.CheckBaseInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserSignedSignaturePayloadId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserSignedSignaturePayload? userSignedSignaturePayload { get; set; }
    }

    // ── PayeeInfo ────────────────────────────────────────────────────────
    // 新增：payeeBkCod／payeeAcctInfo 是 CheckDBExsController 等查詢端點裡
    // payeeBkCod／payeeAcctInfo 條件實際比對的欄位（透過 userSignedInfo.signedPayload.payeeInfo），
    // 之前完全沒有索引。
    [Index("payeeBkCod", Name = "IX_PayeeInfo_PayeeBkCod")]
    [Index("payeeAcctInfo", Name = "IX_PayeeInfo_PayeeAcctInfo")]
    public class PayeeInfo : ECheck.Models.API02.PayeeInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserSignedSignaturePayloadId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserSignedSignaturePayload? userSignedSignaturePayload { get; set; }
    }

    // ── EndorseSignedInfo ────────────────────────────────────────────────
    public class EndorseSignedInfo : ECheck.Models.API02.EndorseSignedInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public CheckDBEx? checkDBEx { get; set; }

        // one-to-one → EndorserSignedSignaturePayload（獨立 table）
        public new EndorserSignedSignaturePayload? signedPayload { get; set; }
    }

    // ── EndorserSignedSignaturePayload ───────────────────────────────────
    public class EndorserSignedSignaturePayload : ECheck.Models.API02.EndorserSignedSignaturePayload
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public EndorseSignedInfo? endorseSignedInfo { get; set; }

        // one-to-one → CheckBaseInfoForEndorser（獨立 table）
        public new CheckBaseInfoForEndorser? checkBaseInfo { get; set; }

        // one-to-one → EndorserInfo（獨立 table）
        public new EndorserInfo? endorserInfo { get; set; }

        // one-to-one → EndorseeInfo（獨立 table）
        public new EndorseeInfo? endorseeInfo { get; set; }
    }

    // ── CheckBaseInfoForEndorser（EndorserSignedSignaturePayload 專屬）────
    public class CheckBaseInfoForEndorser : ECheck.Models.API02.CheckBaseInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 EndorserSignedSignaturePayloadId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public EndorserSignedSignaturePayload? endorserSignedSignaturePayload { get; set; }
    }

    // ── EndorserInfo ─────────────────────────────────────────────────────
    public class EndorserInfo : ECheck.Models.API02.EndorserInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 EndorserSignedSignaturePayloadId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public EndorserSignedSignaturePayload? endorserSignedSignaturePayload { get; set; }
    }

    // ── EndorseeInfo ─────────────────────────────────────────────────────
    // 新增：endorseeBkCod／endorseeAcctInfo 是 CheckDBExsController 等查詢端點裡
    // payeeBkCod／payeeAcctInfo 條件實際比對的欄位（透過 endorseSignedInfo.signedPayload.endorseeInfo），
    // 之前完全沒有索引。
    [Index("endorseeBkCod", Name = "IX_EndorseeInfo_EndorseeBkCod")]
    [Index("endorseeAcctInfo", Name = "IX_EndorseeInfo_EndorseeAcctInfo")]
    public class EndorseeInfo : ECheck.Models.API02.EndorseeInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 EndorserSignedSignaturePayloadId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public EndorserSignedSignaturePayload? endorserSignedSignaturePayload { get; set; }
    }

    // ── DepositCheckInfo ──────────────────────────────────────────────────
    public class DepositCheckInfo : ECheck.Models.API02.DepositCheckInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public CheckDBEx? checkDBEx { get; set; }

        // one-to-one → CheckBaseInfoForDeposit（獨立 table）
        public new CheckBaseInfoForDeposit? checkBaseInfo { get; set; }

        // one-to-one → HolderInfo（獨立 table）
        public new HolderInfo? holderInfo { get; set; }
    }

    // ── CheckBaseInfoForDeposit（DepositCheckInfo 專屬）─────────────────
    public class CheckBaseInfoForDeposit : ECheck.Models.API02.CheckBaseInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 DepositCheckInfoId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public DepositCheckInfo? depositCheckInfo { get; set; }
    }

    // ── HolderInfo ───────────────────────────────────────────────────────
    // 新增：holderBkCod／holderAcctNo 是 CheckDBExsController 等查詢端點裡
    // payeeBkCod／payeeAcctInfo 條件實際比對的欄位（透過 depositCheckInfo.holderInfo），
    // 之前完全沒有索引。
    [Index("holderBkCod", Name = "IX_HolderInfo_HolderBkCod")]
    [Index("holderAcctNo", Name = "IX_HolderInfo_HolderAcctNo")]
    public class HolderInfo : ECheck.Models.API02.HolderInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 DepositCheckInfoId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public DepositCheckInfo? depositCheckInfo { get; set; }
    }

    // ── ReturnCheckInfo ───────────────────────────────────────────────────
    public class ReturnCheckInfo : ECheck.Models.API02.ReturnCheckInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public CheckDBEx? checkDBEx { get; set; }

        // one-to-one → CheckBaseInfoForReturn（獨立 table）
        public new CheckBaseInfoForReturn? checkBaseInfo { get; set; }

        // one-to-one → ReturnInfo（獨立 table）
        public new ReturnInfo? returnInfo { get; set; }
    }

    // ── CheckBaseInfoForReturn（ReturnCheckInfo 專屬）────────────────────
    public class CheckBaseInfoForReturn : ECheck.Models.API02.CheckBaseInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 ReturnCheckInfoId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public ReturnCheckInfo? returnCheckInfo { get; set; }
    }

    // ── ReturnInfo ────────────────────────────────────────────────────────
    public class ReturnInfo : ECheck.Models.API02.ReturnInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 ReturnCheckInfoId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public ReturnCheckInfo? returnCheckInfo { get; set; }
    }

    // ════════════════════════════════════════════════════════════════════
    // Level-1：UserUnsignedData 及其子集合
    // ════════════════════════════════════════════════════════════════════

    // ── UserUnsignedData ──────────────────────────────────────────────────
    public class UserUnsignedData : ECheck.Models.API02.UserUnsignedData
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public CheckDBEx? checkDBEx { get; set; }

        // 覆寫子物件為 Map 子類別型別
        public new CheckInfo? checkInfo { get; set; }

        public new List<EndorsementHistory>? endorsement { get; set; }

        public new Bonds? bonds { get; set; }

        public new List<Proof>? proofs { get; set; }

        public new BankCheck? bankCheck { get; set; }

        public new DiscntInfo? discntInfo { get; set; }
    }

    // ── CheckInfo（one-to-one → UserUnsignedData）────────────────────────
    public class CheckInfo : ECheck.Models.API02.CheckInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserUnsignedDataId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserUnsignedData? userUnsignedData { get; set; }
    }

    // ── Bonds（one-to-one → UserUnsignedData）────────────────────────────
    public class Bonds : ECheck.Models.API02.Bonds
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserUnsignedDataId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserUnsignedData? userUnsignedData { get; set; }
    }

    // ── BankCheck（one-to-one → UserUnsignedData）────────────────────────
    public class BankCheck : ECheck.Models.API02.BankCheck
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserUnsignedDataId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserUnsignedData? userUnsignedData { get; set; }
    }

    // ── EndorsementHistory（one-to-many → UserUnsignedData）──────────────
    public class EndorsementHistory : ECheck.Models.API02.EndorsementHistory
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserUnsignedDataId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserUnsignedData? userUnsignedData { get; set; }

        // one-to-one → HistoryEndorserInfo（獨立 table）
        public new HistoryEndorserInfo? endorserInfo { get; set; }

        // one-to-one → HistoryEndorseeInfo（獨立 table）
        public new HistoryEndorseeInfo? endorseeInfo { get; set; }
    }

    // ── HistoryEndorserInfo（one-to-one → EndorsementHistory）────────────
    public class HistoryEndorserInfo : ECheck.Models.API02.HistoryEndorserInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 EndorsementHistoryId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public EndorsementHistory? endorsementHistory { get; set; }
    }

    // ── HistoryEndorseeInfo（one-to-one → EndorsementHistory）────────────
    public class HistoryEndorseeInfo : ECheck.Models.API02.HistoryEndorseeInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 EndorsementHistoryId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public EndorsementHistory? endorsementHistory { get; set; }
    }

    // ── Proof（one-to-many → UserUnsignedData）───────────────────────────
    public class Proof : ECheck.Models.API02.Proof
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserUnsignedDataId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserUnsignedData? userUnsignedData { get; set; }
    }

    /// <summary>
    /// 融資資訊物件 (txType="03" 融資註記時為必要)[cite: 7]
    /// </summary>
    public class DiscntInfo : ECheck.Models.API04.DiscntInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UserUnsignedDataId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UserUnsignedData? userUnsignedData { get; set; }


        ///// <summary> 融資銀行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(9, MinimumLength = 9)]
        //[RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        //[Display(Name = "融資銀行代號")]
        //[JsonProperty("discntBkCod")]
        //[JsonPropertyName("discntBkCod")]
        //public string discntBkCod { get; set; } //[cite: 7]

        ///// <summary> 融資備償專戶帳號，右靠左補0填滿16位 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(16, MinimumLength = 16)]
        //[RegularExpression(@"^\d{16}$")]
        //[Display(Name = "融資備償專戶帳號")]
        //[JsonProperty("discntAcctNo")]
        //[JsonPropertyName("discntAcctNo")]
        //public string discntAcctNo { get; set; } //[cite: 7]

        ///// <summary> 融資申請人身分證字號或統編 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(10, MinimumLength = 8)]
        //[Display(Name = "融資申請人ID")]
        //[JsonProperty("discntID")]
        //[JsonPropertyName("discntID")]
        //public string discntID { get; set; } //[cite: 7]
    }




    public class CheckDBExQuery
    {
        /// <summary>
        /// 欲提示日期， 如暫不提示則為”99999999”
        /// </summary>
        //[StringLength(8, MinimumLength = 8)]
        public string? prsnClrgD { get; set; } = "99999999";

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        [StringLength(8)]
        public string? checkD { get; set; } = null;
        /// <summary>
        /// 提示行代號
        /// </summary>
        [Display(Name = "提示行代號")]
        //[StringLength(7, MinimumLength = 0)]
        public string? payeeBkCod { get; set; } = null;

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [Display(Name = "執票人帳號")]
        //[StringLength(16, MinimumLength = 0)]
        public string? payeeAcctInfo { get; set; } = null;


        /// <summary>
        /// 票據狀態 "01": issue pending confirm  "02": endorse pending confirm "03": confirmed normal  04: to be paid 05: paid  06: alter pending confirm 03_01...
        /// </summary>
        [Display(Name = "票據狀態")]
        //[StringLength(10, MinimumLength = 0)]
        public string? checkStatus { get; set; } = null;


        /// <summary>
        /// 兌付狀態 
        /// </summary>
        [Display(Name = "兌付狀態")]
        //[StringLength(10, MinimumLength = 0)]
        public string? paidstatus { get; set; } = null;


        //[StringLength(2, MinimumLength = 0)]

        public string? checkType { get; set; } = "61";

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        //[StringLength(9, MinimumLength = 0)]

        public string? checkNo
        {
            get; set;
        } = null;

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        //[StringLength(16, MinimumLength = 0)]

        public string? drwrAcctNo { get; set; } = null;


        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        //[StringLength(9, MinimumLength = 0)]
        public string? payingBkCod { get; set; } = null;

        /// <summary>
        /// 查詢日期起
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        public string? inquBegD { get; set; } = null;

        /// <summary>
        /// 查詢日期迄
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        public string? inquEndD { get; set; } = null;

    }

    /// <summary>
    /// <see cref="CheckDBExQuery"/> 加上分頁參數，用於需要分頁處理查詢結果的端點（例如 QueryCheckLocalThenFeel）。
    /// 不影響原本 <see cref="CheckDBExQuery"/> 的既有用法。
    /// </summary>
    public class CheckDBExQueryEX : CheckDBExQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
    public static class CheckDBExExtensions
    {
        /// <summary>
        /// 將 CheckDBEx（含繼承鏈）轉為展平的 Dictionary。
        /// 跳過有 JsonIgnore 的屬性（DB Id / FK 欄位）。
        /// prefix 用於巢狀路徑，例如 "userUnsignedData.checkInfo.payingPlace"
        /// </summary>
        public static Dictionary<string, object?> ToFlatDictionary(
            this object? obj,
            string prefix = "",
            int maxDepth = 10)
        {
            var result = new Dictionary<string, object?>();
            Flatten(obj, prefix, result, null, maxDepth, 0);
            return result;
        }

        /// <summary>
        /// Same as <see cref="ToFlatDictionary"/>, but also returns each leaf property's [Display(Name=...)]
        /// text (System.ComponentModel.DataAnnotations), keyed by the same flattened path - e.g.
        /// DisplayNames["userUnsignedData.checkInfo.amt"] == "金額". A path with no [Display] attribute is
        /// simply absent from DisplayNames (not present with a null value).
        /// </summary>
        public static (Dictionary<string, object?> Values, Dictionary<string, string> DisplayNames) ToFlatDictionaryWithDisplayNames(
            this object? obj,
            string prefix = "",
            int maxDepth = 10)
        {
            var values = new Dictionary<string, object?>();
            var displayNames = new Dictionary<string, string>();
            Flatten(obj, prefix, values, displayNames, maxDepth, 0);
            return (values, displayNames);
        }

        private static void Flatten(object? obj, string prefix, Dictionary<string, object?> result, Dictionary<string, string>? displayNames, int maxDepth, int depth)
        {
            if (obj == null || depth > maxDepth) return;

            var type = obj.GetType();

            // 純量類型直接加入
            if (IsScalar(type))
            {
                result[prefix] = obj;
                return;
            }

            // 集合類型（List<T> 等）
            if (obj is IEnumerable enumerable && type != typeof(string))
            {
                int i = 0;
                foreach (var item in enumerable)
                    Flatten(item, $"{prefix}[{i++}]", result, displayNames, maxDepth, depth + 1);
                return;
            }

            // 物件：反射所有 public 屬性
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead
                    && !p.GetCustomAttributes<JsonIgnoreAttribute>().Any()          // System.Text.Json
                    && !p.GetCustomAttributes<Newtonsoft.Json.JsonIgnoreAttribute>().Any()) // Newtonsoft
                .GroupBy(p => p.Name)   // new-hidden 屬性以最衍生型別為準
                .Select(g => g.First());

            foreach (var prop in props)
            {
                var key = prefix == "" ? prop.Name : $"{prefix}.{prop.Name}";
                object? val;
                try { val = prop.GetValue(obj); }
                catch { continue; }

                if (displayNames != null)
                {
                    var display = prop.GetCustomAttribute<DisplayAttribute>()?.Name;
                    if (!string.IsNullOrEmpty(display)) displayNames[key] = display;
                }

                if (val == null)
                    result[key] = null;
                else if (IsScalar(prop.PropertyType))
                    result[key] = val;
                else
                    Flatten(val, key, result, displayNames, maxDepth, depth + 1);
            }
        }

        private static bool IsScalar(Type t)
            => t.IsPrimitive
            || t.IsEnum
            || t == typeof(string)
            || t == typeof(decimal)
            || t == typeof(DateTime)
            || t == typeof(DateTimeOffset)
            || t == typeof(Guid)
            || t == typeof(byte[])
            || (Nullable.GetUnderlyingType(t) is { } u && IsScalar(u));

        
    }
}

/*  status
OutGoing:
簽發存入託收  簽發存入託收等待確認

InGoing
簽發存入託收  簽發存入託收等待確認 背書轉讓存入託收 背書轉讓存入託收等待確認  改存存入託收 改存存入託收等待確認

Issue
簽發存入託收  簽發存入託收等待確認 背書轉讓存入託收
 */


/*
 
CheckDBEx 的 propertyPath 完整清單
🔵 Level 0 — 頂層（直接屬性，無需 Include）
propertyPath	型別	說明
paidstatus	string	兌付狀態 "01" / "02"
bizDate	string	對帳營業日期 yyyyMMdd
prsnClrgD	string	提示交換日
checkStatus	string	支票狀態
payingBkCod	string	付款行代號
drwrAcctNo	string	發票人帳號
checkNo	string	支票號碼
checkD	string	發票日
currCod	string	幣別代號
amt	long	金額
checkType	string	支票種類
---
🟢 Level 1 — userUnsignedData
propertyPath	型別	說明
userUnsignedData.memoList	string	補充記載資訊
userUnsignedData.comment	string	附言欄
userUnsignedData.client_ip	string	操作者 IP
---
🟢 Level 2 — userUnsignedData.checkInfo
propertyPath	型別	說明
userUnsignedData.checkInfo.payeeOnly	bool	是否禁止背書轉讓
userUnsignedData.checkInfo.payingPlace	string	付款地
userUnsignedData.checkInfo.payingBkName	string	付款行名稱
userUnsignedData.checkInfo.payingBkTel	string	付款行電話
userUnsignedData.checkInfo.drwr	string	發票人戶名
userUnsignedData.checkInfo.drwrPlace	string	發票地
userUnsignedData.checkInfo.maskName	string	執票人遮蔽戶名
---
🟢 Level 2 — userUnsignedData.bonds
propertyPath	型別	說明
userUnsignedData.bonds.tender	string	標案案號
userUnsignedData.bonds.tenderingCode	string	招標機關代碼
userUnsignedData.bonds.tenderingID	string	招標機關統編
userUnsignedData.bonds.tenderNo	string	招標傳輸次數
userUnsignedData.bonds.bidders	string	投標廠商統編
userUnsignedData.bonds.biddersName	string	投標廠商名稱
userUnsignedData.bonds.biddersAccount	string	投標廠商入帳帳號
userUnsignedData.bonds.applicationID	string	申購者統編/身分證
userUnsignedData.bonds.applicationName	string	申購者姓名
---
🟢 Level 2 — userUnsignedData.bankCheck
propertyPath	型別	說明
userUnsignedData.bankCheck.applicationName	string	申購者姓名
userUnsignedData.bankCheck.applicationID	string	申購者統編/身分證
userUnsignedData.bankCheck.applicationPurpCod	string	申購目的及用途代碼
userUnsignedData.bankCheck.applicationPurpDesc	string	申購目的及用途說明
---
🟢 Level 2 — userUnsignedData.proofs[n]（集合，不可直接 SetProperty）
propertyPath	型別	說明
userUnsignedData.proofs[0].proofName	string	單據名稱
userUnsignedData.proofs[0].proofNumber	string	單據號碼/銷帳編號
userUnsignedData.proofs[0].proofDate	string	單據日期
userUnsignedData.proofs[0].attachFile	string	單據附件檔案
---
🟡 Level 1 — userSignedInfo
propertyPath	型別	說明
userSignedInfo.userSignedSignature	string	發票人 PKCS#7 簽章
userSignedInfo.userSigndValue	string	簽章值
userSignedInfo.signedPayload.checkBaseInfo.checkNo	string	支票號碼
userSignedInfo.signedPayload.checkBaseInfo.amt	long	金額
userSignedInfo.signedPayload.payeeInfo.payeeBkCod	string	提示行代號
userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo	string	執票人帳號
userSignedInfo.signedPayload.payeeInfo.payeeNo	string	執票人身分識別代碼
userSignedInfo.signedPayload.payeeInfo.payeeIdNo	string	執票人身份資訊
---
🟡 Level 1 — endorseSignedInfo
propertyPath	說明
endorseSignedInfo.userSignedSignature	發票人 PKCS#7 簽章
endorseSignedInfo.endorserSignedSignature	背書人 PKCS#7 簽章
endorseSignedInfo.exUserSigndValue	前一手簽章值
endorseSignedInfo.signedPayload.exUserSignValue	前手簽章值
endorseSignedInfo.signedPayload.endorserInfo.endorserName	背書人戶名
endorseSignedInfo.signedPayload.endorserInfo.endorserBank	背書人銀行代號
endorseSignedInfo.signedPayload.endorserInfo.endorserAcct	背書人往來帳號
endorseSignedInfo.signedPayload.endorserInfo.trnsfDate	轉讓日期
endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod	被背書人銀行代號
endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo	被背書人帳號
endorseSignedInfo.signedPayload.endorseeInfo.endorseeNo	被背書人身分識別代碼
endorseSignedInfo.signedPayload.endorseeInfo.endorseeIdNo	被背書人身份資訊
---
🟡 Level 1 — depositCheckInfo
propertyPath	說明
depositCheckInfo.userSignedSignature	發票人 PKCS#7 簽章
depositCheckInfo.endorserSignedSignature	前一手背書人簽章
depositCheckInfo.exUserSigndValue	前一手簽章值
depositCheckInfo.checkBaseInfo.checkNo	支票號碼
depositCheckInfo.checkBaseInfo.amt	金額
depositCheckInfo.holderInfo.holderName	改存執票人完整帳號戶名
depositCheckInfo.holderInfo.holderNo	執票人統編（或身分證）
depositCheckInfo.holderInfo.holderBkCod	改存交易銀行代號
depositCheckInfo.holderInfo.holderAcctNo	改存交易執票人帳號
---
🟡 Level 1 — returnCheckInfo
propertyPath	說明
returnCheckInfo.checkBaseInfo.checkNo	支票號碼
returnCheckInfo.checkBaseInfo.amt	金額
returnCheckInfo.returnInfo.returnBank	前手銀行代號
returnCheckInfo.returnInfo.returnAcct	前手之銀行往來帳號
---
⚠️ 注意：endorsement[n] 和 proofs[n] 是集合，SetProperty 目前因安全限制（拒絕非純量）而無法直接使用；需用 PutCheckDBEx 整筆更新或另加專屬端點處理。

 
 
 
 
 
 */