using System;
using System.Text.Json;
using ITEQ.Accounting.Infrastructure;
using ITEQ.Accounting.Domain.Entities;

namespace ITEQ.Accounting.Infrastructure.Services
{
    public static class AuditLogger
    {
        public static void LogGLPosted(AccountingDbContext db, string eventCode, Guid docId, Guid branchId, string actorUser, Guid journalId, string docType, string docNo, decimal totalDebit, decimal totalCredit)
        {
            var meta = new
            {
                journal_id = journalId,
                doc_type = docType,
                doc_no = docNo,
                totals = new { total_debit = totalDebit, total_credit = totalCredit },
                timestamp = DateTime.UtcNow
            };
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                Action = "GL_POSTED",
                Entity = eventCode,
                EntityId = docId,
                BranchId = branchId,
                ActorUser = actorUser,
                MetaJson = JsonSerializer.Serialize(meta),
                CreatedAt = DateTime.UtcNow
            });
        }

        public static void LogGLDuplicate(AccountingDbContext db, string eventCode, Guid docId, Guid branchId, Guid existingJournalId)
        {
            var meta = new
            {
                existing_journal_id = existingJournalId,
                timestamp = DateTime.UtcNow
            };
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                Action = "GL_POST_SKIPPED_DUPLICATE",
                Entity = eventCode,
                EntityId = docId,
                BranchId = branchId,
                ActorUser = "system",
                MetaJson = JsonSerializer.Serialize(meta),
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
