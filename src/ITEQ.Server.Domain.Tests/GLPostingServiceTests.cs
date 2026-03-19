using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ITEQ.Server.Domain.Tests
{
    public class GLPostingServiceTests
    {
        private ITEQDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<ITEQDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new ITEQDbContext(options);
        }

        [Fact]
        public async Task PostJournalAsync_ThrowsIfNotBalanced()
        {
            var db = CreateDbContext();
            var service = new GLPostingService(db);
            var journal = new GLJournal { Date = DateTime.UtcNow };
            var entries = new List<GLEntry>
            {
                new GLEntry { AccountId = Guid.NewGuid(), Debit = 100, Credit = 0 },
                new GLEntry { AccountId = Guid.NewGuid(), Debit = 0, Credit = 50 }
            };
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostJournalAsync(journal, entries));
        }

        [Fact]
        public async Task PostAndReverseJournal_BalancesToZero()
        {
            var db = CreateDbContext();
            var service = new GLPostingService(db);
            var acc1 = Guid.NewGuid();
            var acc2 = Guid.NewGuid();
            var journal = new GLJournal { Date = DateTime.UtcNow, Reference = "TEST" };
            var entries = new List<GLEntry>
            {
                new GLEntry { AccountId = acc1, Debit = 100, Credit = 0 },
                new GLEntry { AccountId = acc2, Debit = 0, Credit = 100 }
            };
            var jid = await service.PostJournalAsync(journal, entries);
            var rid = await service.ReverseJournalAsync(jid, "test reversal");
            var allEntries = await db.GLEntries.ToListAsync();
            var net = 0m;
            foreach (var e in allEntries)
                net += e.Debit - e.Credit;
            Assert.Equal(0, net);
        }
    }
}
