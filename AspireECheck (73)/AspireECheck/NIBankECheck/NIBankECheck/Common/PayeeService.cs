using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModels;
using NIGateV3._1.Identity;
using Telerik.DataSource;

namespace NIBankECheck.Common
{
    public interface IPayeeService
    {
        Task<PayeeReference> UpsertPayeeAsync(PayeeReference payee);
        Task<IEnumerable<PayeeReference>> GetCandidatesAsync(string drawerAcct, string bankCode, string? prefix);
        Task<int> PurgeStaleRecordsAsync(int monthsOld);
        Task<PayeeReference?> GetByIdAsync(int id);
    }

    public class PayeeService : IPayeeService
    {
        private readonly Identity_DbContextOut _context;

        public PayeeService(Identity_DbContextOut context) => _context = context;

        public async Task<PayeeReference> UpsertPayeeAsync(PayeeReference payee)
        {
            var existing = await _context.PayeeReferences
                .FirstOrDefaultAsync(e =>
                    e.holderName == payee.holderName &&
                    e.payeeAcctInfo == payee.payeeAcctInfo &&
                    e.payeeNo == payee.payeeNo &&
                    e.payeeIdNo == payee.payeeIdNo &&
                    e.payeeBkCod == payee.payeeBkCod &&
                    e.drwrAcctNo == payee.drwrAcctNo &&
                    e.payingBkCod == payee.payingBkCod);

            if (existing == null)
            {
                payee.refCount = 1;
                payee.lastRef = DateTimeOffset.Now;
                _context.PayeeReferences.Add(payee);
                await _context.SaveChangesAsync();
                return payee;
            }

            existing.refCount++;
            existing.lastRef = DateTimeOffset.Now;
            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<IEnumerable<PayeeReference>> GetCandidatesAsync(string drawerAcct, string bankCode, string? prefix)
        {
            var query = _context.PayeeReferences.AsNoTracking()
                .Where(e => e.drwrAcctNo == drawerAcct);

            if (!string.IsNullOrEmpty(bankCode))
                query = query.Where(c => c.payingBkCod.StartsWith(bankCode));

            if (!string.IsNullOrWhiteSpace(prefix))
                query = query.Where(e => e.holderName.StartsWith(prefix.Trim()));

            return await query
                .OrderByDescending(e => e.refCount)
                .ThenByDescending(e => e.lastRef)
                .Take(10)
                .ToListAsync();
        }

        public async Task<int> PurgeStaleRecordsAsync(int monthsOld)
        {
            var cutoff = DateTimeOffset.Now.AddMonths(-monthsOld);
            var stale = _context.PayeeReferences.Where(p => p.lastRef < cutoff && p.refCount <= 1);

            _context.PayeeReferences.RemoveRange(stale);
            return await _context.SaveChangesAsync();
        }

        public async Task<PayeeReference?> GetByIdAsync(int id)
        {
            // FindAsync is optimized for looking up records by their primary key
            return await _context.PayeeReferences.FindAsync(id);
        }
    }
}
