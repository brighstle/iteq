using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Detects pick bins below reorder threshold and manages replenishment task lifecycle.
    /// </summary>
    public class ReplenishmentService
    {
        private readonly WmsDbContext _db;
        private readonly InventoryService _inventory;

        public ReplenishmentService(WmsDbContext db, InventoryService inventory)
        {
            _db = db;
            _inventory = inventory;
        }

        /// <summary>
        /// Scan all pick bins in a warehouse and return those below reorder point
        /// for which no pending replenishment task already exists.
        /// </summary>
        public async Task<List<ReplenishmentCandidate>> DetectLowPickBinsAsync(Guid warehouseId)
        {
            // Pick bins that have qty below threshold
            var pickBinBalances = await _db.InventoryBalances
                .Where(b => b.WarehouseId == warehouseId)
                .Join(_db.Bins.Where(bin => bin.IsPickBin && !bin.IsFrozen),
                      bal => bal.BinId,
                      bin => (Guid?)bin.Id,
                      (bal, bin) => new { Balance = bal, Bin = bin })
                .Where(x => x.Balance.QtyOnHand <= x.Bin.MinQty)
                .ToListAsync();

            // Exclude products already having pending tasks
            var pendingProductBins = await _db.ReplenishmentTasks
                .Where(t => t.WarehouseId == warehouseId && t.Status == "Pending")
                .Select(t => new { t.ProductId, t.ToBinId })
                .ToListAsync();

            var candidates = new List<ReplenishmentCandidate>();
            foreach (var x in pickBinBalances)
            {
                bool alreadyPending = pendingProductBins.Any(p =>
                    p.ProductId == x.Balance.ProductId && p.ToBinId == x.Bin.Id);
                if (alreadyPending) continue;

                // Find a bulk bin with available stock for this product
                var bulkBinBal = await _db.InventoryBalances
                    .Where(b => b.WarehouseId == warehouseId
                                && b.ProductId == x.Balance.ProductId
                                && b.QtyOnHand > 0)
                    .Join(_db.Bins.Where(bin => bin.IsBulkBin && !bin.IsFrozen),
                          bal => bal.BinId,
                          bin => (Guid?)bin.Id,
                          (bal, bin) => new { Balance = bal, Bin = bin })
                    .OrderByDescending(b => b.Balance.QtyOnHand)
                    .FirstOrDefaultAsync();

                if (bulkBinBal == null) continue; // no source stock available

                var replenishQty = x.Bin.MaxQty.HasValue
                    ? x.Bin.MaxQty.Value - x.Balance.QtyOnHand
                    : Math.Min(bulkBinBal.Balance.QtyOnHand, x.Bin.MinQty * 2);

                candidates.Add(new ReplenishmentCandidate
                {
                    ProductId = x.Balance.ProductId,
                    FromBinId = bulkBinBal.Bin.Id,
                    ToBinId = x.Bin.Id,
                    QtyOnHand = x.Balance.QtyOnHand,
                    MinQty = x.Bin.MinQty,
                    SuggestedQty = replenishQty
                });
            }

            return candidates;
        }

        /// <summary>
        /// Create a replenishment task to move stock from a bulk bin to a pick bin.
        /// </summary>
        public async Task<ReplenishmentTask> CreateTaskAsync(
            Guid warehouseId, Guid productId, Guid fromBinId, Guid toBinId,
            decimal qty, string createdBy)
        {
            // Validate bins exist
            var fromBin = await _db.Bins.FindAsync(fromBinId)
                ?? throw new Exception("Source bin not found");
            var toBin = await _db.Bins.FindAsync(toBinId)
                ?? throw new Exception("Destination bin not found");

            if (fromBin.IsFrozen) throw new Exception("Source bin is frozen");
            if (toBin.IsFrozen) throw new Exception("Destination bin is frozen");

            // Validate available stock at source
            var sourceBal = await _db.InventoryBalances
                .FirstOrDefaultAsync(b => b.WarehouseId == warehouseId
                                         && b.ProductId == productId
                                         && b.BinId == fromBinId);
            if (sourceBal == null || sourceBal.QtyOnHand < qty)
                throw new Exception($"Insufficient stock in source bin. Available: {sourceBal?.QtyOnHand ?? 0:F2}");

            var task = new ReplenishmentTask
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId,
                ProductId = productId,
                FromBinId = fromBinId,
                ToBinId = toBinId,
                QtyRequired = qty,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy
            };
            _db.ReplenishmentTasks.Add(task);
            await _db.SaveChangesAsync();
            return task;
        }

        /// <summary>
        /// Confirm replenishment execution: transfers stock and marks task In Progress / Done.
        /// </summary>
        public async Task ConfirmReplenishmentAsync(Guid taskId, decimal qtyMoved, string confirmedBy)
        {
            var task = await _db.ReplenishmentTasks.FindAsync(taskId)
                ?? throw new Exception("Replenishment task not found");
            if (task.Status != "Pending")
                throw new Exception("Only Pending tasks can be confirmed");

            if (qtyMoved <= 0) throw new Exception("Quantity moved must be positive");

            // Transfer stock (uses InventoryService so ledger is updated correctly)
            await _inventory.TransferStockAsync(
                task.WarehouseId,
                task.FromBinId,
                task.ToBinId,
                task.ProductId,
                qtyMoved,
                $"REPLEN:{task.Id}",
                confirmedBy
            );

            task.QtyMoved = qtyMoved;
            task.ConfirmedAt = DateTime.UtcNow;
            task.ConfirmedBy = confirmedBy;
            task.Status = "Done";

            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Cancel a pending replenishment task.
        /// </summary>
        public async Task CancelTaskAsync(Guid taskId, string cancelledBy)
        {
            var task = await _db.ReplenishmentTasks.FindAsync(taskId)
                ?? throw new Exception("Replenishment task not found");
            if (task.Status != "Pending")
                throw new Exception("Only Pending tasks can be cancelled");

            task.Status = "Cancelled";
            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Auto-generate replenishment tasks for all detected low-stock pick bins.
        /// Returns the number of tasks created.
        /// </summary>
        public async Task<int> AutoReplenishAsync(Guid warehouseId, string createdBy)
        {
            var candidates = await DetectLowPickBinsAsync(warehouseId);
            int created = 0;
            foreach (var c in candidates)
            {
                try
                {
                    await CreateTaskAsync(warehouseId, c.ProductId, c.FromBinId, c.ToBinId, c.SuggestedQty, createdBy);
                    created++;
                }
                catch
                {
                    // Skip candidates that fail (e.g., race condition depleted source bin)
                }
            }
            return created;
        }
    }

    public class ReplenishmentCandidate
    {
        public Guid ProductId { get; set; }
        public Guid FromBinId { get; set; }
        public Guid ToBinId { get; set; }
        public decimal QtyOnHand { get; set; }
        public decimal MinQty { get; set; }
        public decimal SuggestedQty { get; set; }
    }
}
