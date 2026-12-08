using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NIGateV3._1.SignModels
{
    /// <summary> One required signer slot, in strict signing order, supplied when creating a PendingIssuance. </summary>
    public class RequiredSignerRequest
    {
        [Required]
        [StringLength(50)]
        public string Kid { get; set; } = null!;

        [StringLength(50)]
        public string? RoleLabel { get; set; }
    }

    /// <summary>
    /// Request body for OutGoingController.CreatePendingIssuance - starts a multi-signature check
    /// issuance awaiting RequiredSigners.Count sequential co-signatures (Option A: strict order,
    /// single growing CMS) before it is ever handed to the existing SendCheck action.
    /// </summary>
    public class CreatePendingIssuanceRequest
    {
        /// <summary> 客戶帳號 - scopes which signer roster this issuance belongs to. </summary>
        [Required]
        [StringLength(50)]
        public string AccountId { get; set; } = null!;

        /// <summary> Frozen identity of whoever initiated this issuance (audit trail only). </summary>
        [Required]
        [StringLength(50)]
        public string CreatedByKid { get; set; } = null!;

        /// <summary>
        /// Same shape GetBase64ToSign takes - what every required signer signs over, via
        /// GetBase64ToSign's own output (see PendingIssuanceStatusDto/GetPendingIssuance for how a
        /// signer's client recovers the exact bytes to sign for an already-created issuance).
        /// </summary>
        [Required]
        public ECheck.Models.API01.UserSignedSignaturePayload SignedPayload { get; set; } = null!;

        /// <summary>
        /// Never signed - a completely separate field from SignedPayload, carried through unchanged
        /// to the final Map.TransData once every required signer has signed.
        /// </summary>
        [Required]
        public ECheck.Models.API01.UserUnsignedData UserUnsignedData { get; set; } = null!;

        /// <summary>
        /// Strict order: index 0 signs first. Optional - when omitted or empty,
        /// CreatePendingIssuance falls back to the account's active AccountRequiredSignerDB roster
        /// (ordered by Order). BadRequest if neither is available.
        /// </summary>
        public List<RequiredSignerRequest>? RequiredSigners { get; set; }

        /// <summary> Defaults to 7 days from creation when omitted. </summary>
        public DateTimeOffset? ExpiresAt { get; set; }
    }

    /// <summary> Request body for OutGoingController.SubmitSignature. </summary>
    public class SubmitSignatureRequest
    {
        [Required]
        public Int64 PendingIssuanceId { get; set; }

        /// <summary> Must match the Kid of the signer slot currently at NextSignerIndex - strict order is enforced. </summary>
        [Required]
        [StringLength(50)]
        public string Kid { get; set; } = null!;

        /// <summary>
        /// This signer's own encapsulated (non-detached) PKCS#7/CMS signature, plain Base64 (matching
        /// BouncyCastlePkcs7Signer.SignBase64's own output convention - not Base64Url), produced over
        /// exactly the bytes GetBase64ToSign would return for this issuance's SignedPayload (i.e.
        /// Base64UrlHelper.Decode of the issuance's own UnsignedPayloadBase64).
        /// </summary>
        [Required]
        public string Pkcs7Base64 { get; set; } = null!;
    }

    /// <summary> Request body for OutGoingController.DeclinePendingIssuance. </summary>
    public class DeclinePendingIssuanceRequest
    {
        [Required]
        public Int64 PendingIssuanceId { get; set; }

        [Required]
        [StringLength(50)]
        public string Kid { get; set; } = null!;

        [StringLength(300)]
        public string? Reason { get; set; }
    }

    /// <summary> One signer slot in a PendingIssuanceStatusDto's signer list. </summary>
    public class PendingIssuanceSignerStatusDto
    {
        public int Order { get; set; }
        public string Kid { get; set; } = null!;
        public string? RoleLabel { get; set; }
        public string Status { get; set; } = null!;
        public DateTimeOffset? ActedAt { get; set; }
    }

    /// <summary>
    /// Read-only view of a PendingIssuanceDB returned by CreatePendingIssuance / GetPendingIssuance /
    /// MyPendingIssuances / SubmitSignature / DeclinePendingIssuance. Deliberately omits
    /// UnsignedPayloadBase64 / PartialSignedCmsBase64 / UserUnsignedDataJson - a signer who needs the
    /// exact bytes to sign calls GetBase64ToSign again themselves; this view is for status/progress
    /// display only.
    /// </summary>
    public class PendingIssuanceStatusDto
    {
        public Int64 Id { get; set; }
        public string AccountId { get; set; } = null!;
        public string CreatedByKid { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public string Status { get; set; } = null!;
        public string? CheckStatusDisplay { get; set; }
        public int NextSignerIndex { get; set; }
        public string? FinalCheckNo { get; set; }
        public List<PendingIssuanceSignerStatusDto> Signers { get; set; } = new List<PendingIssuanceSignerStatusDto>();
    }

    /// <summary>
    /// Replaces the entire active signer roster for one AccountId (GetAccountRequiredSigners /
    /// SetAccountRequiredSigners) - simpler than granular add/remove/reorder endpoints, and matches
    /// the strict-order design: a roster is redefined as one ordered list, not edited piecemeal.
    /// Previous active rows for the account are deactivated (IsActive=false), never deleted, so
    /// history is preserved; RequiredSigners[i] becomes Order=i.
    /// </summary>
    public class SetAccountRequiredSignersRequest
    {
        [Required]
        [StringLength(50)]
        public string AccountId { get; set; } = null!;

        [Required]
        [MinLength(1)]
        public List<RequiredSignerRequest> RequiredSigners { get; set; } = new List<RequiredSignerRequest>();

        /// <summary> Frozen identity of whoever changed the roster (audit trail only). </summary>
        [StringLength(50)]
        public string? UpdatedByKid { get; set; }
    }

    /// <summary> One active roster entry, as returned by GetAccountRequiredSigners. </summary>
    public class AccountRequiredSignerDto
    {
        public int Order { get; set; }
        public string Kid { get; set; } = null!;
        public string? RoleLabel { get; set; }

        /// <summary> Whoever last called SetAccountRequiredSigners to create this row (audit trail only). </summary>
        public string? UpdatedByKid { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
    }
}
