using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Manages stock count sessions:
    /// 1. Create count → populate expected quantities from inventory balances
    /// 2. Activate → freeze bins
    /// 3. Record actual quantities per line
    /// 4. Post variances atomically → adjust stock, unfreeze bins, mark Posted
    /// </summary>
    public class StockCountService
    {
        private readonly WmsDbContext _db;
        private readonly InventoryService _inventory;
        private readonly DocumentSequenceService _docSeq;

        public StockCountService(WmsDbContext db, InventoryService inventory, DocumentSequenceService docSeq)
        {
            _db = db;
            _inventory = inventory;
            _docSeq = docSeq;
        }

        /// <summary>
        /// Create a new stock count session and populate expected quantities.
        /// For Cycle counts a list of binIds can be specified; Full counts include all bins.
        /// </summary>
        public async Task<StockCount> CreateStockCountAsync(
            Guid warehouseId, string countType, string createdBy,
            List<Guid>? binIds = null, string? notes = null)
        {
            var countNo = await _docSeq.NextAsync("COUNT");

            var count = new StockCount
            {
                Id = Guid.NewGuid(),
                CountNo = countNo,
                WarehouseId = warehouseId,
                CountType = countType,
                Status = "Draft",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy,
                Notes = notes
            };
            _db.StockCounts.Add(count);

            // Populate expected quantities from inventory balances
            var balancesQuery = _db.InventoryBalances
                .Where(b => b.WarehouseId == warehouseId);

            if (binIds != null && binIds.Any())
                balancesQuery = balancesQuery.Where(b => b.BinId != null && binIds.Contains(b.BinId.Value));

            var balances = await balancesQuery.ToListAsync();

            foreach (var bal in balances)
            {
                count.Lines.Add(new StockCountLine
                {
                    Id = Guid.NewGuid(),
                    StockCountId = count.Id,
                    ProductId = bal.ProductId,
                    BinId = bal.BinId,
                    QtyExpected = bal.QtyOnHand,
                    UnitCost = bal.AvgCost,
                    IsPosted = false
                });
            }

            await _db.SaveChangesAsync();
            return count;
        }

        /// <summary>
        /// Activate a count session and freeze bins to prevent picking/movement.
        /// </summary>
        public async Task ActivateAndFreezeAsync(Guid stockCountId)
        {
            var count = await _db.StockCounts
                .Include(c => c.Lines)
                .FirstOrDefaultAsync(c => c.Id == stockCountId);
            if (count == null) throw new Exception("Stock count not found");
            if (count.Status != "Draft") throw new Exception("Count must be in Draft status to activate");

            count.Status = "Active";
            count.StartedAt = DateTime.UtcNow;

            // Freeze all bins involved in this count
            var frozenBinIds = count.Lines
                .Where(l => l.BinId.HasValue)
                .Select(l => l.BinId!.Value)
                .Distinct()
                .ToList();

            var bins = await _db.Bins.Where(b => frozenBinIds.Contains(b.Id)).ToListAsync();
            foreach (var bin in bins)
                bin.IsFrozen = true;

            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Record actual counts for one or more lines using (lineId, actualQty) tuples.
        /// </summary>
        public async Task RecordCountAsync(Guid stockCountId, List<(Guid LineId, decimal ActualQty)> counts)
        {
            var count = await _db.StockCounts.FindAsync(stockCountId);
            if (count == null) throw new Exception("Stock count not found");
            if (count.Status != "Active") throw new Exception("Count must be Active to record quantities");

            var lineIds = counts.Select(c => c.LineId).ToList();
            var lines = await _db.StockCountLines
                .Where(l => l.StockCountId == stockCountId && lineIds.Contains(l.Id))
                .ToListAsync();

            foreach (var (lineId, actualQty) in counts)
            {
                var line = lines.FirstOrDefault(l => l.Id == lineId);
                if (line != null)
                    line.QtyActual = actualQty;
            }

            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Post count variances atomically:
        /// - Creates adjustment entries in stock ledger for each line with variance
        /// - Unfreezes bins
        /// - Marks count as Posted
        /// Entire operation is a single SaveChanges — rolls back on failure.
        /// </summary>
        public async Task PostVariancesAsync(Guid stockCountId, string postedBy)
        {
            var count = await _db.StockCounts
                .Include(c => c.Lines)
                .FirstOrDefaultAsync(c => c.Id == stockCountId);
            if (count == null) throw new Exception("Stock count not found");
            if (count.Status != "Active") throw new Exception("Count must be Active to post variances");

            if (count.Lines.Any(l => !l.QtyActual.HasValue))
                throw new Exception("All count lines must have actual quantities before posting");

            var adjNo = await _docSeq.NextAsync("ADJUSTMENT");

            var adjustment = new WmsAdjustment
            {
                Id = Guid.NewGuid(),
                AdjustmentNo = adjNo,
                WarehouseId = count.WarehouseId,
                Reason = $"Stock count variance: {count.CountNo}",
                Status = "Draft",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = postedBy,
                StockCountId = stockCountId
            };
            _db.Adjustments.Add(adjustment);

            // Process each variance line — everything collected before SaveChanges
            foreach (var line in count.Lines.Where(l => l.Variance != 0))
            {
                adjustment.Lines.Add(new WmsAdjustmentLine
                {
                    Id = Guid.NewGuid(),
                    AdjustmentId = adjustment.Id,
                    ProductId = line.ProductId,
                    BinId = line.BinId,
                    LotNo = line.LotNo,
                    QtyAdjust = line.Variance,
                    UnitCost = line.UnitCost
                });

                var warehouseBal = await _inventory.GetCurrentBalanceAsync(count.WarehouseId, line.ProductId);

                _db.WmsStockLedger.Add(new WmsStockLedger
                {
                    Id = Guid.NewGuid(),
                    ProductId = line.ProductId,
                    WarehouseId = count.WarehouseId,
                    BinId = line.BinId,
                    TxType = "COUNT_ADJ",
                    QtyIn = line.Variance > 0 ? line.Variance : 0,
                    QtyOut = line.Variance < 0 ? Math.Abs(line.Variance) : 0,
                    Balance = warehouseBal + line.Variance,
                    UnitCost = line.UnitCost,
                    TotalCost = Math.Abs(line.Variance) * line.UnitCost,
                    Reference = $"COUNT:{count.CountNo}",
                    PostedAt = DateTime.UtcNow,
                    PostedBy = postedBy,
                    DocumentId = adjustment.Id
                });

                // Update InventoryBalance snapshot
                var bal = await _db.InventoryBalances
                    .Where(b => b.WarehouseId == count.WarehouseId
                                && b.ProductId == line.ProductId
                                && b.BinId == line.BinId)
                    .FirstOrDefaultAsync();
                if (bal != null)
                {
                    bal.QtyOnHand = Math.Max(0, bal.QtyOnHand + line.Variance);
                    bal.LastUpdated = DateTime.UtcNow;
                }

                // Update bin inventory
                if (line.BinId.HasValue)
                {
                    var inv = await _db.Inventories
                        .Where(i => i.BinId == line.BinId.Value && i.ProductId == line.ProductId)
                        .FirstOrDefaultAsync();
                    if (inv != null)
                        inv.Quantity = Math.Max(0, inv.Quantity + (int)line.Variance);
                }

                line.IsPosted = true;
            }

            adjustment.Status = "Posted";
            adjustment.PostedAt = DateTime.UtcNow;

            // Unfreeze all bins
            var binIds = count.Lines
                .Where(l => l.BinId.HasValue)
                .Select(l => l.BinId!.Value)
                .Distinct()
                .ToList();
            var bins = await _db.Bins.Where(b => binIds.Contains(b.Id)).ToListAsync();
            foreach (var bin in bins)
                bin.IsFrozen = false;

            count.Status = "Posted";
            count.PostedAt = DateTime.UtcNow;
            count.PostedBy = postedBy;

            // Single atomic SaveChanges — any failure rolls back all changes
            await _db.SaveChangesAsync();
        }
    }
}
