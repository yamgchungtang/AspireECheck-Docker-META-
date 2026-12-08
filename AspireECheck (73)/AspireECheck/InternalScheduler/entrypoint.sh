#!/bin/bash
# InternalScheduler/entrypoint.sh
#
# Replaces the in-process schedulers that used to run inside nibank-api
# (Quartz [Scheduled] jobs, see NIBankECheck/Common/PendingConfirmationScheduler.cs)
# and niadminv1-api (a self-looping BackgroundService, see
# NIAdminV1/Common/SigningNotifications.cs's SigningMaintenanceService). Both were
# pulled out so those two APIs could be scaled to multiple replicas without
# duplicate-firing their sweeps. This container now holds the only "schedule" in
# the system: three loops, each POSTing to an internal-only endpoint on its own
# interval, authenticated with a shared secret header.
#
# Not cron-based on purpose: standard cron (including busybox crond, which this
# image could otherwise use) has a 1-minute granularity floor, but the P4 sweep
# needs a 20-second cadence -- a plain shell loop with `sleep` has no such floor
# and needs no extra scheduling dependency.

set -u

: "${NIBANK_API_URL:?NIBANK_API_URL is required, e.g. http://nibank-api:8082}"
: "${NIADMINV1_API_URL:?NIADMINV1_API_URL is required, e.g. http://niadminv1-api:8083}"
: "${INTERNAL_SCHEDULER_SECRET:?INTERNAL_SCHEDULER_SECRET is required}"

PENDING_CONFIRMATIONS_INTERVAL_SECONDS="${PENDING_CONFIRMATIONS_INTERVAL_SECONDS:-20}"
EXPIRED_ISSUANCES_INTERVAL_SECONDS="${EXPIRED_ISSUANCES_INTERVAL_SECONDS:-300}"
SIGNING_SWEEP_INTERVAL_SECONDS="${SIGNING_SWEEP_INTERVAL_SECONDS:-300}"

call() {
  local url="$1"
  if ! curl -fsS -m 15 -X POST -H "X-Internal-Scheduler-Secret: ${INTERNAL_SCHEDULER_SECRET}" "$url" >/dev/null; then
    echo "$(date -u +%FT%TZ) WARN: call to ${url} failed" >&2
  fi
}

loop() {
  local url="$1"
  local interval="$2"
  while true; do
    call "$url"
    sleep "$interval"
  done
}

loop "${NIBANK_API_URL}/internal/sweep/pending-confirmations" "${PENDING_CONFIRMATIONS_INTERVAL_SECONDS}" &
loop "${NIBANK_API_URL}/internal/sweep/expired-issuances" "${EXPIRED_ISSUANCES_INTERVAL_SECONDS}" &
loop "${NIADMINV1_API_URL}/internal/maintenance/signing-sweep" "${SIGNING_SWEEP_INTERVAL_SECONDS}" &

# If any one loop's subshell exits (it shouldn't -- the loops are infinite and
# call() swallows curl failures), exit the whole container so the orchestrator's
# restart_policy gives it a clean restart rather than silently running with a
# dead loop.
wait -n
exit $?
