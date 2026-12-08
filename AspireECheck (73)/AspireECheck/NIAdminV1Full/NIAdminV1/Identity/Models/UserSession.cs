using System.ComponentModel.DataAnnotations;

namespace NIAdminV1.Identity.Models
{
    public class UserSession
    {
        public string UserId { get; set; }
        [Key]
        public string SessionId { get; set; }
        public DateTimeOffset LastActive { get; set; }
    }
}
