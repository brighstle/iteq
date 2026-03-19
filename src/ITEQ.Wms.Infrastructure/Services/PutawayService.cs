using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Generates putaway task suggestions after a goods receipt is posted,
    /// and confirms putaway moves (physically placing stock into bins).
    /// </summary>
    public class PutawayService
    {
        private readonly WmsDbContext _db;
        private readonly InventoryService _inventory;

        public PutawayService(WmsDbContext db, InventoryService inventory)
        {
            _db = db;
            _inventory = inventory;
        }

        /// <summary>
        /// After posting a purchase receipt, generate one putaway task per receipt line.
        /// Selects best bin using simple heuristic: prefer existing pick bins with available capacity.
        /// </summary>
        public async Task<List<PutawayTask>> GeneratePutawayTasksAsync(Guid receiptId)
        {
            var receipt = await _db.PurchaseReceipts
                .Include(r => r.Lines)
                .FirstOrDefaultAsync(r => r.Id == receiptId);

            if (receipt == null) throw new Exception("Purchase receipt not found");
            if (receipt.Status != "Posted") throw new Exception("Receipt must be in Posted status before generating putaway tasks");

            var existingTasks = await _db.PutawayTasks.Where(t => t.ReceiptId == receiptId).ToListAsync();
            if (existingTasks.Any()) return existingTasks; // idempotent

            var tasks = new List<PutawayTask>();
            foreach (var line in receipt.Lines)
            {
                var suggestedBin = await SuggestBinAsync(receipt.WarehouseId, line.ProductId, line.QtyReceived);
                var task = new PutawayTask
                {
                    Id = Guid.NewGuid(),
                    ReceiptId = receiptId,
                    ReceiptLineId = line.Id,
                    ProductId = line.ProductId,
                    Sku = line.Sku,
                    Qty = line.QtyReceived,
                    LotNo = line.LotNo,
                    SuggestedBinId = suggestedBin,
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                };
                tasks.Add(task);
            }

            await _db.PutawayTasks.AddRangeAsync(tasks);
            await _db.SaveChangesAsync();
            return tasks;
        }

        /// <summary>
        /// Confirms a putaway task — moves stock into the actual bin.
        /// Stock was already received at the warehouse level; this places it into a specific bin.
        /// </summary>
        public async Task ConfirmPutawayAsync(Guid taskId, Guid actualBinId, string confirmedBy)
        {
            var task = await _db.PutawayTasks.FindAsync(taskId);
            if (task == null) throw new Exception("Putaway task not found");
            if (task.Status == "Confirmed") return; // idempotent
            if (task.Status != "Pending") throw new Exception($"Task is in status {task.Status}, cannot confirm");

            // Check bin exists and is not frozen
            var bin = await _db.Bins.FindAsync(actualBinId);
            if (bin == null) throw new Exception("Target bin not found");
            if (bin.IsFrozen) throw new Exception($"Bin {bin.Code} is frozen and cannot receive stock");

            // Get receipt line for cost info
            var line = await _db.PurchaseReceiptLines.FindAsync(task.ReceiptLineId);
            if (line == null) throw new Exception("Receipt line not found");

            // Get receipt for warehouse
            var receipt = await _db.PurchaseReceipts.FindAsync(task.ReceiptId);
            if (receipt == null) throw new Exception("Receipt not found");

            // Move stock into bin
            await _inventory.ReceiveStockAsync(
                receipt.WarehouseId, actualBinId, task.ProductId,
                task.Qty, line.UnitCost, $"PUTAWAY:{task.Id}",
                confirmedBy, task.LotNo);

            task.ActualBinId = actualBinId;
            task.Status = "Confirmed";
            task.CompletedAt = DateTime.UtcNow;
            task.AssignedTo = confirmedBy;

            await _db.SaveChangesAsync();
        }

        private async Task<Guid?> SuggestBinAsync(Guid warehouseId, Guid productId, decimal qty)
        {
            // Priority 1: existing bin for this product with available capacity
            var existingBin = await _db.InventoryBalances
                .Where(b => b.WarehouseId == warehouseId && b.ProductId == productId)
                .Join(_db.Bins, b => b.BinId, bin => (Guid?)bin.Id, (b, bin) => new { b, bin })
                .Where(x => !x.bin.IsFrozen)
                .Select(x => x.bin.Id)
                .FirstOrDefaultAsync();

            if (existingBin != Guid.Empty) return existingBin;

            // Priority 2: any available pick bin in this warehouse
            var pickBin = await _db.Bins
                .Where(b => b.WarehouseId == warehouseId && b.IsPickBin && !b.IsFrozen)
                .OrderBy(b => b.SortOrder)
                .Select(b => b.Id)
                .FirstOrDefaultAsync();

            if (pickBin != Guid.Empty) return pickBin;

            // Priority 3: any bin in this warehouse
            var anyBin = await _db.Bins
                .Where(b => b.WarehouseId == warehouseId && !b.IsFrozen)
                .OrderBy(b => b.SortOrder)
                .Select(b => b.Id)
                .FirstOrDefaultAsync();

            return anyBin != Guid.Empty ? anyBin : (Guid?)null;
        }
    }
}
