using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ITEQ.POS.Domain;

namespace ITEQ.POS.Infrastructure.Services
{
    public class PosSaleOrchestrator
    {
        private readonly PosDbContext _db;
        public PosSaleOrchestrator(PosDbContext db) => _db = db;

        public async Task<Guid> PostSaleAtomicAsync(PosSale sale, List<PosSaleLine> lines, List<PosPayment> payments)
        {
            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                // 1. Add sale, lines, payments
                _db.PosSales.Add(sale);
                _db.PosSaleLines.AddRange(lines);
                _db.PosPayments.AddRange(payments);
                // 2. TODO: Stock OUT (call WMS/Stock service)
                // 3. TODO: GL posting (call AccountingPostingOrchestrator)
                // 4. TODO: VAT posting (call VAT engine)
                // 5. TODO: Audit log
                // 6. Enqueue outbox message for integrations (e.g. eTIMS, MPesa)
                _db.OutboxMessages.Add(new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    Type = "POS_SALE",
                    PayloadJson = System.Text.Json.JsonSerializer.Serialize(new { sale, lines, payments }),
                    Status = "Pending",
                    Retries = 0,
                    NextAttemptAt = DateTime.UtcNow.AddMinutes(1),
                    CreatedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                return sale.Id;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
    }
}
