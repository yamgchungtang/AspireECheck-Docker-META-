using Microsoft.Extensions.Logging;
using NIAdminV1.Common; // ScheduledAttribute (see MyScheduleService.cs) - same using TokenRefreshScheduler uses.
// CheckStatusMonitorService is declared in the global namespace (no `namespace` wrapper in
// Services/CheckStatusMonitorService.cs), so no `using` is needed to reference it here.

namespace NIBankECheck.Common
{
    /// <summary>
    /// Drives the P4 sweep ("電子支票OpenAPI介接規格說明書銀行版" 肆-二-(一)-1-D「P4發生及解除」):
    /// finds any CheckDBEx record still stuck on a "...等待確認" status past its 30-second wait for P3
    /// (the platform's result-notification callback), and sends a P4 query (QryTxResult) for each.
    /// Runs independently of any particular incoming request, so it survives app restarts and keeps
    /// retrying on every tick until each record resolves - unlike the per-request Task.Delay(30s)
    /// fire-and-forget approach it originally replaced, which only ever checked once and was lost
    /// entirely if the process restarted mid-wait.
    ///
    /// NOT self-scheduling: these two methods used to run as in-process Quartz jobs (via the
    /// [Scheduled] attribute - see MyScheduleService.cs), which forced nibank-api to stay at a single
    /// replica so the jobs wouldn't duplicate-fire. They are now triggered externally, on the same
    /// cadence, by POSTing to Controllers/InternalSweepController.cs's endpoints (see the "scheduler"
    /// service in docker-stack.swarm.yml) - nibank-api itself no longer runs any scheduler in-process.
    /// </summary>
    public class PendingConfirmationScheduler
    {
        private readonly CheckStatusMonitorService _checkStatusMonitor;
        private readonly ILogger<PendingConfirmationScheduler> _logger;

        public PendingConfirmationScheduler(
            CheckStatusMonitorService checkStatusMonitor,
            ILogger<PendingConfirmationScheduler> logger)
        {
            _checkStatusMonitor = checkStatusMonitor;
            _logger = logger;
        }

        // Called externally every 20 seconds by the scheduler container - frequent enough to catch the
        // spec's 30-second P4 window promptly, infrequent enough not to hammer the database or the
        // platform. CheckStatusMonitorService.SweepPendingConfirmationsAsync itself skips any record
        // queried within the last 30 seconds (lastP4QueryAt), so overlapping calls (e.g. a slow previous
        // call still in flight) don't cause duplicate P4 queries for the same record.
        public async Task SweepPendingConfirmationsEvery20Seconds()
        {
            _logger.LogInformation("Scheduled P4 sweep (SweepPendingConfirmationsAsync) start.");
            try
            {
                await _checkStatusMonitor.SweepPendingConfirmationsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scheduled P4 sweep failed.");
            }
            _logger.LogInformation("Scheduled P4 sweep (SweepPendingConfirmationsAsync) end.");
        }

        // Called externally every 5 minutes by the scheduler container - PendingIssuance.ExpiresAt
        // defaults to 7 days out, so this doesn't need P4's 20-second cadence; it only needs to catch up
        // before anyone next looks at an expired record. CheckStatusMonitorService.SweepExpiredPendingIssuancesAsync
        // marks any PendingIssuanceDB still AwaitingSignatures past its ExpiresAt as Expired - the same
        // side effect OutGoingController.SubmitSignature already applies lazily if a signer happens to
        // submit after expiry, but this sweep catches the far more common case where nobody ever submits again.
        public async Task SweepExpiredPendingIssuancesEvery5Minutes()
        {
            _logger.LogInformation("Scheduled PendingIssuance expiry sweep (SweepExpiredPendingIssuancesAsync) start.");
            try
            {
                await _checkStatusMonitor.SweepExpiredPendingIssuancesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scheduled PendingIssuance expiry sweep failed.");
            }
            _logger.LogInformation("Scheduled PendingIssuance expiry sweep (SweepExpiredPendingIssuancesAsync) end.");
        }
    }
}
