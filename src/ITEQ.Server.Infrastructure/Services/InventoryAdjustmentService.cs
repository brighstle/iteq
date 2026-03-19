using System;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class InventoryAdjustmentService
    {
        private readonly ITEQDbContext _db;
        public InventoryAdjustmentService(ITEQDbContext db) => _db = db;

        public async Task<Guid> AdjustStockAsync(Guid productId, int qtyDelta, string reason,
            Guid? warehouseId = null, string createdBy = "System")
        {
            var whId = warehouseId ?? Guid.Empty;
            var lastBalance = await _db.StockLedgers
                .Where(l => l.ProductId == productId)
                .SumAsync(l => l.QtyIn - l.QtyOut);

            if (lastBalance + qtyDelta < 0)
                throw new InvalidOperationException(
                    $"Adjustment of {qtyDelta} would result in negative stock (current: {lastBalance}).");

            var ledger = new StockLedger
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                WarehouseId = whId,
                Date = DateTime.UtcNow,
                QtyIn = qtyDelta > 0 ? qtyDelta : 0,
                QtyOut = qtyDelta < 0 ? Math.Abs(qtyDelta) : 0,
                Balance = lastBalance + qtyDelta,
                BranchId = Guid.Empty,
                Reference = reason,
                CreatedBy = createdBy
            };

            _db.StockLedgers.Add(ledger);
            await _db.SaveChangesAsync();
            return ledger.Id;
        }
    }
}
