using Microsoft.AspNetCore.Mvc;
using NIBankECheck.Common;
using System.Security.Cryptography;
using System.Text;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// Internal-only control-plane endpoints for the sweep jobs that used to run as in-process Quartz
    /// jobs inside this API (see PendingConfirmationScheduler.cs). They were pulled out so nibank-api
    /// itself could be scaled to multiple replicas without duplicate-firing the sweeps -- a single
    /// external scheduler container (see the "scheduler" service in docker-stack.swarm.yml) now calls
    /// these endpoints on the same cadence the Quartz jobs used to run at.
    ///
    /// This is NOT a business API: it must never be published on a host port (internal overlay network
    /// only), and is protected by a shared secret rather than the bank-API auth scheme, since its only
    /// legitimate caller is the scheduler container.
    /// </summary>
    [ApiController]
    [Route("internal/sweep")]
    public class InternalSweepController : ControllerBase
    {
        private const string SecretHeaderName = "X-Internal-Scheduler-Secret";

        private readonly PendingConfirmationScheduler _scheduler;
        private readonly IConfiguration _config;
        private readonly ILogger<InternalSweepController> _logger;

        public InternalSweepController(
            PendingConfirmationScheduler scheduler,
            IConfiguration config,
            ILogger<InternalSweepController> logger)
        {
            _scheduler = scheduler;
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
                _logger.LogError("InternalScheduler:Secret is not configured -- rejecting internal sweep request.");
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

        /// <summary>Was the Quartz job on "0/20 * * * * ?" (every 20 seconds).</summary>
        [HttpPost("pending-confirmations")]
        public async Task<IActionResult> SweepPendingConfirmations()
        {
            if (!IsAuthorized())
            {
                _logger.LogWarning(
                    "Unauthorized internal sweep request to pending-confirmations from {RemoteIp}.",
                    HttpContext.Connection.RemoteIpAddress);
                return Unauthorized();
            }

            await _scheduler.SweepPendingConfirmationsEvery20Seconds();
            return Ok();
        }

        /// <summary>Was the Quartz job on "0 */5 * * * ?" (every 5 minutes).</summary>
        [HttpPost("expired-issuances")]
        public async Task<IActionResult> SweepExpiredIssuances()
        {
            if (!IsAuthorized())
            {
                _logger.LogWarning(
                    "Unauthorized internal sweep request to expired-issuances from {RemoteIp}.",
                    HttpContext.Connection.RemoteIpAddress);
                return Unauthorized();
            }

            await _scheduler.SweepExpiredPendingIssuancesEvery5Minutes();
            return Ok();
        }
    }
}
