using System.ComponentModel.DataAnnotations;

namespace NIGateV3._1.Identity.Models
{
    public class FidoAuditLog
    {
        public int Id { get; set; }

        [Required]
        [StringLength(256)]
        public string User { get; set; } = string.Empty;

        [Required]
        public string Sig { get; set; } = string.Empty;

        [Required]
        public string Data { get; set; } = string.Empty;

        [Required]
        public string Client { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}