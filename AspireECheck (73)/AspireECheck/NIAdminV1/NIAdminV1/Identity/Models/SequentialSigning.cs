using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NIAdminV1.Identity.Models
{
    // =====================================================================================
    // Sequential (multi-signer) signing for ORGANIZATION check accounts.
    //
    //  Organization  ──< OrganizationAccount   (which check accounts the org owns)
    //  Organization  ──< OrganizationSigner >── AspNetUsers   (many-to-many; a person may sign
    //                                                          for several organizations)
    //  SigningRequest ──< SigningRequestStep   (strict order; frozen at creation)
    //                 ──< SigningRequestEvent  (audit trail)
    //  UserNotification                        (in-app inbox; also pushed via SignalR / e-mail)
    //
    // The pending item lives here in NIAdminV1, next to the identities and the certificate
    // bindings (AspNetUserTokens: NIAdminV1 / ECheck). Only when the last signer has signed is
    // the merged CMS handed to NIBankECheck's SendCheck.
    // =====================================================================================

    /// <summary>An organization that owns one or more check accounts and has several signers.</summary>
    [Index(nameof(OrgCode), IsUnique = true)]
    public class Organization
    {
        [Key] public long Id { get; set; }

        /// <summary>Business identifier, e.g. the unified business number.</summary>
        [Required, StringLength(20)] public string OrgCode { get; set; } = null!;

        [Required, StringLength(100)] public string Name { get; set; } = null!;

        /// <summary>The organization's own NIAdminV1 account (AspNetUsers.Id). It administers the
        /// roster; it does not sign.</summary>
        [Required, StringLength(450)] public string OrgUserId { get; set; } = null!;

        public bool IsActive { get; set; } = true;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public List<OrganizationAccount> Accounts { get; set; } = new();
        public List<OrganizationSigner> Signers { get; set; } = new();
    }

    /// <summary>A check account (paying bank + account number) owned by an organization.</summary>
    [Index(nameof(PayingBkCod), nameof(DrwrAcctNo), IsUnique = true)]
    public class OrganizationAccount
    {
        [Key] public long Id { get; set; }
        public long OrganizationId { get; set; }
        [ForeignKey(nameof(OrganizationId))] public Organization Organization { get; set; } = null!;

        [Required, StringLength(9)] public string PayingBkCod { get; set; } = null!;
        [Required, StringLength(16)] public string DrwrAcctNo { get; set; } = null!;
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Membership of one person (an AspNetUsers account) in one organization. A person may have
    /// several rows - one per organization. Certificate binding is per PERSON (AspNetUserTokens),
    /// not per membership.
    /// </summary>
    [Index(nameof(OrganizationId), nameof(UserId), IsUnique = true)]
    [Index(nameof(UserId))]
    public class OrganizationSigner
    {
        [Key] public long Id { get; set; }
        public long OrganizationId { get; set; }
        [ForeignKey(nameof(OrganizationId))] public Organization Organization { get; set; } = null!;

        [Required, StringLength(450)] public string UserId { get; set; } = null!;

        /// <summary>Display only, e.g. 經辦 / 主管 / 總經理.</summary>
        [StringLength(50)] public string? RoleLabel { get; set; }

        /// <summary>Largest check amount (TWD) this person may sign for this organization.
        /// null = unlimited. Checked when a request is created AND again when the person signs.</summary>
        [Column(TypeName = "decimal(18,0)")] public decimal? AmountLimit { get; set; }

        /// <summary>May start a signing request.</summary>
        public bool CanInitiate { get; set; } = true;

        /// <summary>Position in the organization's default signing order; null = not in the default chain.</summary>
        public int? DefaultOrder { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    public enum SigningRequestStatus
    {
        AwaitingSignatures = 0,
        /// <summary>All signers signed; merged CMS accepted by SendCheck.</summary>
        Complete = 1,
        Rejected = 2,
        Expired = 3,
        Cancelled = 4,
        /// <summary>All signers signed but SendCheck failed; can be retried by an organization admin.</summary>
        SubmitFailed = 5,
    }

    public enum SigningStepStatus { Pending = 0, Signed = 1, Declined = 2 }

    [Index(nameof(OrganizationId))]
    [Index(nameof(Status))]
    public class SigningRequest
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();

        public long OrganizationId { get; set; }
        [ForeignKey(nameof(OrganizationId))] public Organization Organization { get; set; } = null!;

        [Required, StringLength(9)] public string PayingBkCod { get; set; } = null!;
        [Required, StringLength(16)] public string DrwrAcctNo { get; set; } = null!;

        [Required, StringLength(450)] public string InitiatedByUserId { get; set; } = null!;

        /// <summary>Amount copied from the payload for limit checks and the inbox list.</summary>
        [Column(TypeName = "decimal(18,0)")] public decimal Amount { get; set; }
        [StringLength(20)] public string? CheckNo { get; set; }

        /// <summary>GetBase64ToSign's output for the payload: the bytes every signer signs (as UTF-8 text).</summary>
        [Required, Column(TypeName = "nvarchar(max)")] public string UnsignedPayloadBase64 { get; set; } = null!;

        /// <summary>Never signed; carried through to TransData.userUnsignedData.</summary>
        [Column(TypeName = "nvarchar(max)")] public string? UserUnsignedDataJson { get; set; }

        /// <summary>Merged CMS so far (plain Base64); null until the first signer has signed.</summary>
        [Column(TypeName = "nvarchar(max)")] public string? PartialSignedCmsBase64 { get; set; }

        public SigningRequestStatus Status { get; set; } = SigningRequestStatus.AwaitingSignatures;
        public int NextStepIndex { get; set; } = 0;

        [StringLength(30)] public string? StatusDisplay { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }

        /// <summary>Raw result text of the SendCheck call (success or failure), for support.</summary>
        [Column(TypeName = "nvarchar(max)")] public string? SubmitResult { get; set; }

        [Timestamp] public byte[]? RowVersion { get; set; }

        public List<SigningRequestStep> Steps { get; set; } = new();
        public List<SigningRequestEvent> Events { get; set; } = new();
    }

    [Index(nameof(SigningRequestId), nameof(Order), IsUnique = true)]
    [Index(nameof(SignerUserId))]
    public class SigningRequestStep
    {
        [Key] public long Id { get; set; }
        public Guid SigningRequestId { get; set; }
        [ForeignKey(nameof(SigningRequestId))] public SigningRequest SigningRequest { get; set; } = null!;

        /// <summary>0-based position in the signing order.</summary>
        public int Order { get; set; }

        [Required, StringLength(450)] public string SignerUserId { get; set; } = null!;
        [StringLength(256)] public string? SignerUserName { get; set; }
        [StringLength(50)] public string? RoleLabel { get; set; }

        /// <summary>Snapshot of the member's limit at creation (the live limit is re-checked at signing).</summary>
        [Column(TypeName = "decimal(18,0)")] public decimal? AmountLimitSnapshot { get; set; }

        public SigningStepStatus Status { get; set; } = SigningStepStatus.Pending;
        public DateTimeOffset? ActedAt { get; set; }

        /// <summary>Thumbprint of the certificate that produced the signature.</summary>
        [StringLength(64)] public string? CertThumbprint { get; set; }

        /// <summary>Hex SHA-256 of this step's signature value; the next signer's chain attribute commits to it.</summary>
        [StringLength(64)] public string? SignatureHashHex { get; set; }

        [StringLength(300)] public string? DeclineReason { get; set; }
    }

    public class SigningRequestEvent
    {
        [Key] public long Id { get; set; }
        public Guid SigningRequestId { get; set; }
        [ForeignKey(nameof(SigningRequestId))] public SigningRequest SigningRequest { get; set; } = null!;

        public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
        [StringLength(450)] public string? ActorUserId { get; set; }

        /// <summary>Created | Notified | Signed | Declined | Cancelled | Expired | Completed | SubmitFailed | Resubmitted</summary>
        [Required, StringLength(20)] public string Action { get; set; } = null!;
        [StringLength(300)] public string? Detail { get; set; }
    }

    /// <summary>In-app notification (inbox). Also the source for SignalR push and e-mail.</summary>
    [Index(nameof(UserId), nameof(ReadAt))]
    public class UserNotification
    {
        [Key] public long Id { get; set; }
        [Required, StringLength(450)] public string UserId { get; set; } = null!;

        /// <summary>SignRequested | SignedByPrevious | Completed | Rejected | Cancelled | Expired | Reminder</summary>
        [Required, StringLength(30)] public string Type { get; set; } = null!;
        [Required, StringLength(200)] public string Title { get; set; } = null!;
        [StringLength(1000)] public string? Body { get; set; }
        public Guid? SigningRequestId { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? ReadAt { get; set; }
        public DateTimeOffset? EmailSentAt { get; set; }
        public DateTimeOffset? PushedAt { get; set; }
    }
}
