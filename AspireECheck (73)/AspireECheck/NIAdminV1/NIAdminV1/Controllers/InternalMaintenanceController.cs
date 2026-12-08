using Microsoft.AspNetCore.Mvc;
using NIAdminV1.Common;
using System.Security.Cryptography;
using System.Text;

namespace NIAdminV1.Controllers
{
    /// <summary>
    /// Internal-only control-plane endpoint for the signing-maintenance sweep that used to run as a
    /// self-looping BackgroundService inside this API (see SigningNotifications.cs's
    /// SigningMaintenanceService). It was pulled out so niadminv1-api itself could be scaled to multiple
    /// replicas without duplicate-firing the sweep -- a single external scheduler container (see the
    /// "scheduler" service in docker-stack.swarm.yml) now calls this endpoint on the same cadence the
    /// BackgroundService used to run at.
    ///
    /// This is NOT a business API: it must never be published on a host port (internal overlay network
    /// only), and is protected by a shared secret rather than the bank-API auth scheme, since its only
    /// legitimate caller is the scheduler container.
    /// </summary>
    [ApiController]
    [Route("internal/maintenance")]
    public class InternalMaintenanceController : ControllerBase
    {
        private const string SecretHeaderName = "X-Internal-Scheduler-Secret";

        private readonly SigningMaintenanceService _maintenance;
        private readonly IConfiguration _config;
        private readonly ILogger<InternalMaintenanceController> _logger;

        public InternalMaintenanceController(
            SigningMaintenanceService maintenance,
            IConfiguration config,
            ILogger<InternalMaintenanceController> logger)
        {
            _maintenance = maintenance;
            _config = config;
            _logger = logger;
        }

        /// <summary>
        /// Fails closed: an unconfigured secret is treated as "reject everything", never as
        /// "no auth required". Uses a fixed-time comparison so response timing can't be used to guess
        /// the secret one byte at a time.
        /// </summary>
        private bool IsAuthorized()
        {
            var expected = _config["InternalScheduler:Secret"];
            if (string.IsNullOrEmpty(expected))
            {
                _logger.LogError("InternalScheduler:Secret is not configured -- rejecting internal maintenance request.");
                return false;
            }

            if (!Request.Headers.TryGetValue(SecretHeaderName, out var provided) || string.IsNullOrEmpty(provided))
            {
                return false;
            }

            var expectedBytes = Encoding.UTF8.GetBytes(expected);
            var providedBytes = Encoding.UTF8.GetBytes(provided.ToString());
            if (expectedBytes.Length != providedBytes.Length)
            {
                return false;
            }
            return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
        }

        /// <summary>Was the BackgroundService's loop body, on a "SequentialSigning:SweepMinutes" (default 5) interval.</summary>
        [HttpPost("signing-sweep")]
        public async Task<IActionResult> SigningSweep()
        {
            if (!IsAuthorized())
            {
                _logger.LogWarning(
                    "Unauthorized internal maintenance request to signing-sweep from {RemoteIp}.",
                    HttpContext.Connection.RemoteIpAddress);
                return Unauthorized();
            }

            await _maintenance.RunSweepAsync();
            return Ok();
        }
    }
}
