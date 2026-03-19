using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class GLPostingService
    {
        private readonly ITEQDbContext _db;
        public GLPostingService(ITEQDbContext db) => _db = db;

        public async Task<bool> IsPeriodLocked(DateTime date)
        {
            return await _db.FiscalPeriods
                .AnyAsync(p => p.IsClosed && date >= p.StartDate && date <= p.EndDate);
        }

        public async Task<Guid> PostJournalAsync(GLJournal journal, List<GLEntry> entries)
        {
            if (entries == null || entries.Count == 0)
                throw new InvalidOperationException("A journal must have at least one entry.");

            var totalDebit = entries.Sum(e => e.Debit);
            var totalCredit = entries.Sum(e => e.Credit);
            if (Math.Round(totalDebit, 4) != Math.Round(totalCredit, 4))
                throw new InvalidOperationException(
                    $"Journal is not balanced: debits {totalDebit:F4} ≠ credits {totalCredit:F4}.");

            if (journal.Id == Guid.Empty)
                journal.Id = Guid.NewGuid();

            _db.GLJournals.Add(journal);

            foreach (var entry in entries)
            {
                entry.Id = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id;
                entry.JournalId = journal.Id;
                _db.GLEntries.Add(entry);
            }

            await _db.SaveChangesAsync();
            return journal.Id;
        }

        public async Task<Guid> ReverseJournalAsync(Guid journalId, string reason)
        {
            var original = await _db.GLJournals
                .Include(j => j.Entries)
                .FirstOrDefaultAsync(j => j.Id == journalId);

            if (original == null)
                throw new Exception($"Journal {journalId} not found");

            var reversal = new GLJournal
            {
                Id = Guid.NewGuid(),
                Date = DateTime.UtcNow,
                Reference = $"REV-{original.Reference}",
                Description = $"Reversal of {original.Reference}: {reason}",
                BranchId = original.BranchId,
                DepartmentId = original.DepartmentId,
                CostCenterId = original.CostCenterId
            };

            _db.GLJournals.Add(reversal);

            if (original.Entries != null)
            {
                foreach (var entry in original.Entries)
                {
                    _db.GLEntries.Add(new GLEntry
                    {
                        Id = Guid.NewGuid(),
                        JournalId = reversal.Id,
                        AccountId = entry.AccountId,
                        Debit = entry.Credit,
                        Credit = entry.Debit,
                        Description = $"Reversal: {entry.Description}"
                    });
                }
            }

            await _db.SaveChangesAsync();
            return reversal.Id;
        }
    }
}
