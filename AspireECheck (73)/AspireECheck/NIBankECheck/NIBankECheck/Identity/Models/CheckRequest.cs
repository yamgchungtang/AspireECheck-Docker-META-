using System.ComponentModel.DataAnnotations;

namespace NIGateV3._1.Identity.Models
{
    public class CheckRequest
    {
        [Required]
        [StringLength(256)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(256)]
        public string Payee { get; set; } = string.Empty;

        [Required]
        [StringLength(128)]
        public string CheckId { get; set; } = string.Empty;
    }
}