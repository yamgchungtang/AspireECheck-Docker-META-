using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NIGateV3._1.Identity.Models
{
    public class FidoStoredCredential
    {
        public int Id { get; set; }

        [Required]
        [StringLength(256)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public byte[] UserHandle { get; set; } = Array.Empty<byte>();

        [Required]
        public byte[] CredentialId { get; set; } = Array.Empty<byte>();

        [Required]
        public byte[] PublicKey { get; set; } = Array.Empty<byte>();

        public uint SignatureCounter { get; set; }

        [Required]
        [StringLength(64)]
        public string CredType { get; set; } = "public-key";

        public bool IsBackupEligible { get; set; }

        public bool IsBackedUp { get; set; }

        [NotMapped]
        public string? TransportsJson { get; set; }
    }
}
