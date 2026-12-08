using System.ComponentModel.DataAnnotations;

namespace NIAdminV1.Identity.Models
{
    public enum SigningIntentStatus
    {
        PendingAuth = 0,
        Verified = 1,
        Consumed = 2,
        Expired = 3,
    }

    /// <summary>
    /// Binds a FIDO2 step-up authentication ceremony to the specific document being signed,
    /// so the custodial signing endpoint can confirm both "the user approved this via
    /// Face ID/Touch ID" AND "the document hasn't changed since" before it calls
    /// Pkcs7Signer. One-time use: Status moves PendingAuth -> Verified -> Consumed.
    /// </summary>
    public class SigningIntent
    {
        [Key]
        public Guid IntentId { get; set; } = Guid.NewGuid();

        public string UserId { get; set; } = null!;

        /// <summary>SHA-256 hash of the canonicalized document/payload being signed.</summary>
        public byte[] DocumentHash { get; set; } = null!;

        /// <summary>The random WebAuthn challenge issued for this intent's assertion ceremony.</summary>
        public byte[] Challenge { get; set; } = null!;

        /// <summary>The full serialized Fido2NetLib AssertionOptions for this ceremony
        /// (AssertionOptions.ToJson()) - Challenge above is kept for a quick audit look
        /// but verification itself needs the whole options object back via
        /// AssertionOptions.FromJson(OptionsJson), passed as MakeAssertionAsync's
        /// OriginalOptions.</summary>
        public string OptionsJson { get; set; } = null!;

        public SigningIntentStatus Status { get; set; } = SigningIntentStatus.PendingAuth;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset ExpiresAt { get; set; }
    }
}
