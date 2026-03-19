using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Accounting.Domain.Entities;
using ITEQ.Accounting.Infrastructure;
using ITEQ.Accounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ITEQ.Accounting.Tests
{
    public class AtomicPostingTests
            // ...existing code...
    {
        [Fact]
        public async Task GLPostingFails_StockAndGLRollback()
        {
            var options = new DbContextOptionsBuilder<AccountingDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var db = new AccountingDbContext(options);
            db.ChartOfAccounts.Add(new ChartOfAccount { Id = Guid.NewGuid(), BranchId = Guid.NewGuid(), Name = "Inventory Asset", IsActive = true });
            db.SaveChanges();
            var branchId = db.ChartOfAccounts.First().BranchId;
            var docId = Guid.NewGuid();
            var docNo = "GR-001";
            var amount = 100m;
            // Remove required account to force failure
            db.ChartOfAccounts.Remove(db.ChartOfAccounts.First(a => a.Name == "Inventory Asset"));
            db.SaveChanges();
            var orchestrator = new AccountingPostingOrchestrator(db);
            var lines = new System.Collections.Generic.List<PostingLine>
            {
                new PostingLine { AccountId = Guid.NewGuid(), Debit = amount, Credit = 0 },
                new PostingLine { AccountId = Guid.NewGuid(), Debit = 0, Credit = amount }
            };
            await Assert.ThrowsAsync<Exception>(async () =>
                await orchestrator.PostDocumentAsync("WMS_GOODS_RECEIPT", branchId, "WMS_GOODS_RECEIPT", docId, docNo, "Goods receipt", DateTime.UtcNow, lines));
            Assert.Empty(db.GLJournals);
            Assert.Empty(db.GLEntries);
            Assert.Empty(db.AuditLogs);
        }

        [Fact]
        public async Task DuplicateGLJournal_PreventedAndAudited()
        {
            var options = new DbContextOptionsBuilder<AccountingDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var db = new AccountingDbContext(options);
            var branchId = Guid.NewGuid();
            var assetId = Guid.NewGuid();
            var clearingId = Guid.NewGuid();
            db.ChartOfAccounts.Add(new ChartOfAccount { Id = assetId, BranchId = branchId, Name = "Inventory Asset", IsActive = true });
            db.ChartOfAccounts.Add(new ChartOfAccount { Id = clearingId, BranchId = branchId, Name = "Inventory Clearing", IsActive = true });
            var profileId = Guid.NewGuid();
            db.PostingProfiles.Add(new PostingProfile { Id = profileId, BranchId = branchId, ProfileCode = "WMS_GOODS_RECEIPT", Name = "Goods Receipt", IsActive = true });
            db.PostingProfileLines.Add(new PostingProfileLine { Id = Guid.NewGuid(), ProfileId = profileId, EventCode = "WMS_GOODS_RECEIPT", DebitAccountId = assetId, CreditAccountId = clearingId });
            db.SaveChanges();
            var docId = Guid.NewGuid();
            var docNo = "GR-002";
            var amount = 100m;
            var orchestrator = new AccountingPostingOrchestrator(db);
            var lines = new System.Collections.Generic.List<PostingLine>
            {
                new PostingLine { AccountId = assetId, Debit = amount, Credit = 0 },
                new PostingLine { AccountId = clearingId, Debit = 0, Credit = amount }
            };
            var journalId1 = await orchestrator.PostDocumentAsync("WMS_GOODS_RECEIPT", branchId, "WMS_GOODS_RECEIPT", docId, docNo, "Goods receipt", DateTime.UtcNow, lines);
            var journalId2 = await orchestrator.PostDocumentAsync("WMS_GOODS_RECEIPT", branchId, "WMS_GOODS_RECEIPT", docId, docNo, "Goods receipt", DateTime.UtcNow, lines);
            Assert.Equal(journalId1, journalId2);
            Assert.Single(db.GLJournals);
            Assert.Single(db.AuditLogs.Where(a => a.Action == "GL_POSTED"));
            Assert.Single(db.AuditLogs.Where(a => a.Action == "GL_POST_SKIPPED_DUPLICATE"));
        }
    }
}
