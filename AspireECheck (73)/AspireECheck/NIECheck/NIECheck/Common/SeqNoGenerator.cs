using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Models.ECheckModelsG;
using NIGateV3._1.Identity;
using System.Data;
using System.ComponentModel.DataAnnotations;
namespace NIGateV3._1.Common
{
    public class DailySeqCounter
    {
        [Key]
        [StringLength(8)]
        public string BizDate { get; set; } = null!; // yyyyMMdd

        public int LastValue { get; set; } // 1..9_999_999
    }


    public interface ISeqNoGenerator
    {
        Task<string> GenerateAsync(CancellationToken ct = default);
    }

    public class SeqNoGenerator : ISeqNoGenerator
    {
        private readonly IDbContextFactory<Identity_DbContext> _dbFactory;

        public SeqNoGenerator(IDbContextFactory<Identity_DbContext> dbFactory) => _dbFactory = dbFactory;

        public async Task<string> GenerateAsync(CancellationToken ct = default)
        {
            var bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");

            // A dedicated, factory-created context - never the one shared/scoped with whatever
            // controller action called this. SaveChangesAsync() below has no way to flush only the
            // DailySeqCounter row; on a shared context it flushes everything the caller had already
            // staged too, so an unrelated save failure elsewhere in that unit of work (e.g. a missing
            // required field on an EndorsementHistory row IssueController built earlier in the same
            // request) would surface right here as a DbUpdateException and get misread as seqNo retry
            // contention. See Program.cs's AddDbContextFactory<Identity_DbContext> registration.
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            // Identity_DbContext (both the shared scoped one and this factory-created one - see
            // Program.cs) is registered with EnableRetryOnFailure (SqlServerRetryingExecutionStrategy),
            // and EF Core refuses to let a manually-managed user transaction (Database.BeginTransactionAsync
            // below) run under a retrying strategy directly: if a transient fault happened mid-transaction,
            // the strategy needs to be able to replay the *entire* unit of work (open connection, begin
            // transaction, query, save, commit), not just resume from wherever BeginTransactionAsync happened
            // to be - hence "The configured execution strategy... does not support user-initiated
            // transactions." Wrapping the whole retry loop in CreateExecutionStrategy().ExecuteAsync(...) is
            // EF Core's documented fix: the outer strategy retries the whole delegate (including a fresh
            // BeginTransactionAsync) on transient SQL errors, while the inner for-loop still does its own
            // separate retry on DbUpdateException (a PK race between two concurrent "first request of the
            // day" callers both trying to insert the same BizDate row) - the two loops handle different
            // failure kinds and are both still needed.
            var strategy = db.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                Exception? lastDbUpdateException = null;
                for (int retry = 0; retry < 3; retry++)
                {
                    await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                    try
                    {
                        var row = await db.Set<DailySeqCounter>().SingleOrDefaultAsync(x => x.BizDate == bizDate, ct);

                        if (row is null)
                        {
                            row = new DailySeqCounter { BizDate = bizDate, LastValue = 1 };
                            db.Add(row);
                        }
                        else
                        {
                            row.LastValue++;
                        }

                        if (row.LastValue > 9_999_999)
                            throw new InvalidOperationException("當日 seqNo 已超過 7 碼上限。");

                        await db.SaveChangesAsync(ct);
                        await tx.CommitAsync(ct);

                        return row.LastValue.ToString("D7"); // 0000001 ~ 9999999
                    }
                    // No `when (retry < 2)` guard here (as an earlier version of this had) - that
                    // filter only catches DbUpdateException on attempts 0 and 1; on the 3rd/final
                    // attempt (retry == 2) the filter is false, so a DbUpdateException there isn't
                    // caught by this clause at all and propagates straight out of GenerateAsync as a
                    // raw, unhandled DbUpdateException - the throw new InvalidOperationException(
                    // "產生 seqNo 失敗，請重試。") after the loop below was meant to be the graceful
                    // "exhausted all retries" error, but was actually unreachable dead code: the loop
                    // can only fall through to it if every iteration completes without returning or
                    // throwing, which never happens. Catching unconditionally here lets the for loop's
                    // own `retry < 3` bound decide when to stop retrying, so the last failure rolls
                    // back cleanly and falls through to that friendly message instead.
                    catch (DbUpdateException ex)
                    {
                        // 競爭時重試 - but under IsolationLevel.Serializable, SQL Server
                        // implements the conflict as a range-lock deadlock (msg 1205), not a distinct
                        // snapshot-style serialization failure - and a deadlock always makes SQL Server
                        // itself abort/roll back the losing transaction as the deadlock victim before
                        // the DbUpdateException even reaches here. Calling RollbackAsync on that already-
                        // dead tx then throws its own exception ("This SqlTransaction has completed; it
                        // is no longer usable."), which - since nothing was catching it - escaped this
                        // catch block entirely and crashed the whole retry loop instead of actually
                        // retrying. There's nothing left to roll back in that case (the server already
                        // did it, and `await using` disposes the dead tx object safely regardless), so
                        // swallow a failed rollback here and let the loop retry.
                        lastDbUpdateException = ex;
                        try
                        {
                            await tx.RollbackAsync(ct);
                        }
                        catch
                        {
                        }
                    }
                }

                throw new InvalidOperationException("產生 seqNo 失敗，請重試。", lastDbUpdateException);
            });
        }
    }
}
