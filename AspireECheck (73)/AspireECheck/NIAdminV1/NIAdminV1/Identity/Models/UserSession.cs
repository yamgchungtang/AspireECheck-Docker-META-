using System.ComponentModel.DataAnnotations;

namespace NIAdminV1.Identity.Models
{
    public class UserSession
    {
        public string UserId { get; set; }
        [Key]
        public string SessionId { get; set; }
        public DateTimeOffset LastActive { get; set; }

        /// <summary>
        /// Per-user idle-timeout override in seconds, snapshotted at login time from the user's
        /// "NISessionIdle" Identity claim (see LoginService.LoginCore). Null means "no override" -
        /// LoginController.ScheduledLogout() falls back to the global ActionIdleTimeSecond config.
        /// </summary>
        public int? IdleTimeoutSeconds { get; set; }
    }
}
