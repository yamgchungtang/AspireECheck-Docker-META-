using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JsonIgnoreAttribute = System.Text.Json.Serialization.JsonIgnoreAttribute;

namespace NIECheckCommon.Models.ECheckModelsG
{
    /// <summary>
    /// Status of a PendingIssuanceDB record as a whole (see PendingIssuanceSignerDB.Status for
    /// per-signer state). Stored as its string name, not the numeric default - see the
    /// HasConversion&lt;string&gt;() calls in Identity_DbContextOut.OnModelCreating.
    /// </summary>
    public enum PendingIssuanceStatus
    {
        AwaitingSignatures,
        Complete,     // all required signers done, already handed to SendCheck
        Rejected,     // a signer declined
        Expired,      // exceeded ExpiresAt before completion
        Cancelled,    // admin/initiator cancelled
    }

    public enum SignerSlotStatus
    {
        Pending,
        Signed,
        Declined,
    }

    /// <summary>
    /// A check issuance awaiting one or more sequential co-signatures (multi-signature / Option A:
    /// a single growing CMS/PKCS#7 blob carrying one SignerInfo per signer, in a strictly enforced
    /// order - see PartialSignedCmsBase64 and listPendingIssuanceSignerDB). Rows belong in
    /// Identity_DbContextOut alongside CheckInfoDB, since OutGoingController.SendCheck is the
    /// eventual destination for a completed record. A row here is not itself a submitted check:
    /// only once Status reaches Complete is a Map.TransData built from UserUnsignedDataJson and
    /// PartialSignedCmsBase64 and handed to the existing SendCheck action unchanged.
    /// </summary>
    [Index("AccountId", Name = "IX_PendingIssuanceDB_AccountId")]
    [Index("Status", Name = "IX_PendingIssuanceDB_Status")]
    public class PendingIssuanceDB
    {
        public Int64 Id { get; set; }

        /// <summary> 客戶帳號 - bank-client account this issuance belongs to (scopes the signer roster). </summary>
        [Required]
        [StringLength(50)]
        [Display(Name = "客戶帳號")]
        public string AccountId { get; set; } = null!;

        /// <summary> 建立者 kid - frozen identity of whoever initiated this issuance. </summary>
        [Required]
        [StringLength(50)]
        [Display(Name = "建立者")]
        public string CreatedByKid { get; set; } = null!;

        [Display(Name = "建立時間")]
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        /// <summary> 逾期時間 - past this time, CheckStatusMonitorService should flip Status to Expired. </summary>
        [Display(Name = "逾期時間")]
        public DateTimeOffset ExpiresAt { get; set; }

        [Display(Name = "狀態")]
        public PendingIssuanceStatus Status { get; set; } = PendingIssuanceStatus.AwaitingSignatures;

        /// <summary>
        /// Composite checkStatus-style display value surfaced in IssueQuery/InGoingQuery/
        /// OutGoingQuery (see CheckStatusOptions.cs), e.g. "待簽署(1/2)".
        /// </summary>
        [StringLength(30)]
        [Display(Name = "顯示狀態")]
        public string? CheckStatusDisplay { get; set; }

        /// <summary>
        /// The base64 payload every signer signs over - i.e. GetBase64ToSign's OUTPUT for the
        /// caller-supplied ECheck.Models.API01.UserSignedSignaturePayload, not GetBase64ToSign's own
        /// (differently-shaped) input. Each signer's client independently produces an *encapsulated*
        /// (non-detached) PKCS#7/CMS signature over exactly these bytes - see
        /// PendingIssuancesController's merge step, which requires the content to be embedded
        /// (Pkcs7ContentExtractor.Extract/ToUserSignedInfo cannot recover it otherwise).
        /// </summary>
        [Required]
        [Column(TypeName = "nvarchar(max)")]
        public string UnsignedPayloadBase64 { get; set; } = null!;

        /// <summary>
        /// The caller-supplied ECheck.Models.API01.UserUnsignedData for this issuance, serialized as
        /// JSON (same JsonSerializerSettings as GetBase64ToSign: camelCase, Formatting.None). This is
        /// a *different* field from UnsignedPayloadBase64/checkBaseInfo - it is never signed, and is
        /// carried through unchanged only so the final Map.TransData.userUnsignedData can be
        /// reconstructed once Status reaches Complete.
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        public string? UserUnsignedDataJson { get; set; }

        /// <summary>
        /// The single growing, encapsulated CMS/PKCS#7 blob (Option A). Null until the first signer
        /// acts; from the second signer on, re-built by BouncyCastlePkcs7Signer.MergeSignedData from
        /// the existing blob plus the newly submitted signer's own solo blob - both must encapsulate
        /// the identical UnsignedPayloadBase64 content.
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        public string? PartialSignedCmsBase64 { get; set; }

        /// <summary> Redundant with listPendingIssuanceSignerDB but convenient for the gate check. </summary>
        public int NextSignerIndex { get; set; } = 0;

        /// <summary> 支票號碼 - set once Status reaches Complete and SendCheck has accepted the submission. </summary>
        [StringLength(20)]
        [Display(Name = "支票號碼")]
        public string? FinalCheckNo { get; set; }

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking) - guards concurrent signature submissions racing on the
        /// same slot. A conflicting write throws DbUpdateConcurrencyException.
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        public List<PendingIssuanceSignerDB> listPendingIssuanceSignerDB { get; set; } = new List<PendingIssuanceSignerDB>();

        public List<PendingIssuanceEventDB> listPendingIssuanceEventDB { get; set; } = new List<PendingIssuanceEventDB>();
    }

    /// <summary>
    /// One required signer slot in a PendingIssuanceDB's strict order, frozen at creation time from
    /// the account's role roster - see Order for position, Kid for the frozen identity. RoleLabel
    /// is display-only and is never consulted when enforcing order.
    /// </summary>
    [Index("PendingIssuanceDBId", "Order", Name = "IX_PendingIssuanceSignerDB_Order", IsUnique = true)]
    public class PendingIssuanceSignerDB
    {
        public Int64 Id { get; set; }

        /// <summary> 0-based position in the required signing sequence. </summary>
        public int Order { get; set; }

        /// <summary> 簽署人 kid - frozen identity, e.g. "EC-9910000-02", matching GenerateSignaturePost's kid. </summary>
        [Required]
        [StringLength(50)]
        [Display(Name = "簽署人 kid")]
        public string Kid { get; set; } = null!;

        /// <summary> 角色 - display only, e.g. "Approver". Never used for enforcement. </summary>
        [StringLength(50)]
        [Display(Name = "角色")]
        public string? RoleLabel { get; set; }

        [Display(Name = "狀態")]
        public SignerSlotStatus Status { get; set; } = SignerSlotStatus.Pending;

        [Display(Name = "簽署時間")]
        public DateTimeOffset? ActedAt { get; set; }

        public Int64 PendingIssuanceDBId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public virtual PendingIssuanceDB pendingIssuanceDB { get; set; } = null!;
    }

    /// <summary>
    /// Audit-trail entry for a PendingIssuanceDB - who did what, when. Independent of what's
    /// recoverable from PartialSignedCmsBase64 alone.
    /// </summary>
    public class PendingIssuanceEventDB
    {
        public Int64 Id { get; set; }

        [Display(Name = "時間")]
        public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;

        [StringLength(50)]
        [Display(Name = "操作者 kid")]
        public string? ActorKid { get; set; }

        /// <summary> "Created" | "Signed" | "Declined" | "Expired" | "Cancelled" </summary>
        [Required]
        [StringLength(20)]
        [Display(Name = "動作")]
        public string Action { get; set; } = null!;

        [StringLength(300)]
        [Display(Name = "備註")]
        public string? Detail { get; set; }

        public Int64 PendingIssuanceDBId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public virtual PendingIssuanceDB pendingIssuanceDB { get; set; } = null!;
    }

    /// <summary>
    /// 帳戶／角色簽署人名冊 - 定義某個 AccountId 建立 PendingIssuance 時，若呼叫端未
    /// 明確提供 RequiredSigners，預設應依序要求哪些 Kid 完成聯合簽署（Option A：嚴格
    /// 順序）。IsActive=false 代表歷史（已停用）名冊項目，保留供稽核，不參與查詢。
    /// Kid 為純業務識別字串（比照 PendingIssuanceSignerDB.Kid 的用法），不與
    /// AspNetUsers 建立外鍵關聯 - 簽署憑證／金鑰的佈建與使用者登入帳號本為兩件事。
    /// </summary>
    [Index("AccountId", Name = "IX_AccountRequiredSignerDB_AccountId")]
    public class AccountRequiredSignerDB
    {
        public Int64 Id { get; set; }

        /// <summary> 客戶帳號 - 分行代碼＋帳號（例如 "0040071" + 最多16位數字）。 </summary>
        [Required]
        [StringLength(50)]
        [Display(Name = "客戶帳號")]
        public string AccountId { get; set; } = null!;

        /// <summary> 0-based 簽署順序位置，供 CreatePendingIssuance 依序凍結為 PendingIssuanceSignerDB.Order。 </summary>
        public int Order { get; set; }

        /// <summary> 簽署人 kid - 純業務識別字串，比照 PendingIssuanceSignerDB.Kid。 </summary>
        [Required]
        [StringLength(50)]
        [Display(Name = "簽署人 kid")]
        public string Kid { get; set; } = null!;

        /// <summary> 角色 - 顯示用，例如 "分行經理"。 </summary>
        [StringLength(50)]
        [Display(Name = "角色")]
        public string? RoleLabel { get; set; }

        /// <summary> 是否為目前生效名冊項目 - 停用而非刪除，保留歷史紀錄。 </summary>
        [Display(Name = "是否生效")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// 發起此次 SetAccountRequiredSigners 調用的 kid（稽核用，非強制）-
        /// 比照 PendingIssuanceDB.CreatedByKid 的做法，因為每次整筆取代名冊都會新增
        /// 一批行（舊行停用而非刪除），所以這是每一行自己的「設定者」，
        /// 不是可變的「最後修改者」。
        /// </summary>
        [StringLength(50)]
        [Display(Name = "設定者 kid")]
        public string? UpdatedByKid { get; set; }

        [Display(Name = "建立時間")]
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        [Timestamp]
        public byte[]? RowRevision { get; set; }
    }
}
