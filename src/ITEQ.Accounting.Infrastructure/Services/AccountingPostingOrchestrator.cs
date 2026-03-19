using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Accounting.Domain.Entities;

namespace ITEQ.Accounting.Infrastructure.Services
{
    public class PostingLine
    {
        public Guid AccountId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? CostCenterId { get; set; }
    }

    public class AccountingPostingOrchestrator
    {
        private readonly AccountingDbContext _db;
        public AccountingPostingOrchestrator(AccountingDbContext db) => _db = db;

        public async Task<Guid> PostDocumentAsync(string eventCode, Guid branchId, string docType, Guid docId, string docNo, string memo, DateTime eventDate, List<PostingLine> lines, string actorUser = "system")
        {
            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                // Idempotency: check for existing journal
                var existing = _db.GLJournals.FirstOrDefault(j => j.DocType == docType && j.DocId == docId);
                if (existing != null)
                {
                    AuditLogger.LogGLDuplicate(_db, eventCode, docId, branchId, existing.Id);
                    await _db.SaveChangesAsync();
                    await tx.CommitAsync();
                    return existing.Id;
                }

                // Load posting profile and lines
                var profile = _db.PostingProfiles.FirstOrDefault(p => p.ProfileCode == eventCode && p.BranchId == branchId && p.IsActive);
                if (profile == null) throw new Exception($"Posting profile not found for event {eventCode} and branch {branchId}");
                var mappings = _db.PostingProfileLines.Where(l => l.ProfileId == profile.Id && l.EventCode == eventCode).ToList();
                if (!mappings.Any()) throw new Exception($"Posting profile mapping missing for event {eventCode} and branch {branchId}");

                // Validate DR=CR
                var totalDr = lines.Sum(l => l.Debit);
                var totalCr = lines.Sum(l => l.Credit);
                if (totalDr != totalCr) throw new Exception("Unbalanced journal: DR != CR");

                // Validate accounts against mappings
                foreach (var line in lines)
                {
                    var valid = mappings.Any(m => m.DebitAccountId == line.AccountId || m.CreditAccountId == line.AccountId);
                    if (!valid) throw new Exception($"Account {line.AccountId} not mapped for event {eventCode} in profile {profile.Id}");
                }

                // VAT calculation (if needed)
                // Example: for ARInvoice, APBill, etc. (lines must have TaxCodeId)
                foreach (var line in lines)
                {
                    // VAT logic placeholder: extend as needed for each document type
                }

                // Create journal
                var journal = new GLJournal
                {
                    Id = Guid.NewGuid(),
                    BranchId = branchId,
                    DocType = docType,
                    DocId = docId,
                    DocNo = docNo,
                    Memo = memo,
                    PostedAt = eventDate,
                    PostedBy = actorUser
                };
                _db.GLJournals.Add(journal);

                // Create entries
                foreach (var line in lines)
                {
                    var entry = new GLEntry
                    {
                        Id = Guid.NewGuid(),
                        BranchId = branchId,
                        JournalId = journal.Id,
                        AccountId = line.AccountId,
                        Debit = line.Debit,
                        Credit = line.Credit,
                        DepartmentId = line.DepartmentId,
                        CostCenterId = line.CostCenterId,
                        EntryDate = eventDate,
                        CreatedAt = DateTime.UtcNow
                    };
                    _db.GLEntries.Add(entry);
                }
                await _db.SaveChangesAsync();
                AuditLogger.LogGLPosted(_db, eventCode, docId, branchId, actorUser, journal.Id, docType, docNo, totalDr, totalCr);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                return journal.Id;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
            }
        }
