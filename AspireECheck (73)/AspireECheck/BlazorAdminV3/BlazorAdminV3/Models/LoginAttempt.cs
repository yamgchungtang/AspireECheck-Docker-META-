using System;
using System.ComponentModel.DataAnnotations;

namespace BlazorAdminV3.Models
{
    /// <summary>
    /// Records login attempts for audit and security purposes
    /// </summary>
    public class LoginAttempt
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(25)]
        public string Username { get; set; }

        [Required]
        [StringLength(50)]
        public string IpAddress { get; set; }

        [Required]
        public bool IsSuccessful { get; set; }

        [Required]
        public DateTime AttemptTime { get; set; }

        [StringLength(500)]
        public string UserAgent { get; set; }

        [StringLength(500)]
        public string ErrorMessage { get; set; }

        /// <summary>
        /// Session ID for tracking
        /// </summary>
        [StringLength(100)]
        public string SessionId { get; set; }
    }
}
