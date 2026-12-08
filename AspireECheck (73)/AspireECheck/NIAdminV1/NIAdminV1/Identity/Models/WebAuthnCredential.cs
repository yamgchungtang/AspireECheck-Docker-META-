using System.ComponentModel.DataAnnotations;

namespace NIAdminV1.Identity.Models
{
    /// <summary>
    /// One registered FIDO2/passkey credential for a user. A user can have more than one
    /// (e.g. one per device), so this is keyed by its own Id with a plain UserId column -
    /// same loose-FK convention as UserSession.UserId (no navigation property, no DB-level
    /// foreign key constraint).
    /// </summary>
    public class WebAuthnCredential
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public string UserId { get; set; } = null!;

        /// <summary>CredentialId from the authenticator, as returned by Fido2NetLib.</summary>
        public byte[] CredentialId { get; set; } = null!;

        public byte[] PublicKey { get; set; } = null!;

        public byte[] UserHandle { get; set; } = null!;

        public uint SignatureCounter { get; set; }

        public string CredType { get; set; } = null!;

        public Guid AaGuid { get; set; }

        /// <summary>User-facing label set at registration time, e.g. "iPhone - Face ID".</summary>
        public string? DeviceName { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
