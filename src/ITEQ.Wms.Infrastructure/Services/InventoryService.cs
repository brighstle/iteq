using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Core inventory service — all stock mutations go through here.
    /// Every method updates: WmsStockLedger, InventoryBalance, WmsFifoLayer, Inventory (bin qty).
    /// All mutations are atomic within a single SaveChanges call.
    /// </summary>
    public class InventoryService
    {
        private readonly WmsDbContext _db;

        public InventoryService(WmsDbContext db)
        {
            _db = db;
        }

        // ----------------------------------------------------------------
        // RECEIVE STOCK (Inbound)
        // ----------------------------------------------------------------
        public async Task ReceiveStockAsync(
            Guid warehouseId, Guid binId, Guid productId,
            decimal qty, decimal unitCost, string reference,
            string postedBy, string? lotNo = null, string? serialNo = null)
        {
            if (qty <= 0) throw new ArgumentException("Receive qty must be positive");

            // 1. Update bin inventory
            await AdjustBinInventoryAsync(binId, productId, (int)qty);

            // 2. Upsert inventory balance
            await UpsertBalanceAsync(warehouseId, binId, productId, qty, 0, unitCost);

            // 3. Create FIFO layer
            var fifo = new WmsFifoLayer
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                WarehouseId = warehouseId,
                BinId = binId,
                ReceivedAt = DateTime.UtcNow,
                LotNo = lotNo,
                QtyReceived = qty,
                QtyRemaining = qty,
                UnitCost = unitCost,
                ReceiptRef = reference,
                Exhausted = false
            };
            _db.FifoLayers.Add(fifo);

            // 4. Append to stock ledger
            var previous = await GetCurrentBalanceAsync(warehouseId, productId);
            _db.WmsStockLedger.Add(new WmsStockLedger
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                WarehouseId = warehouseId,
                BinId = binId,
                TxType = "RECEIVE",
                QtyIn = qty,
                QtyOut = 0,
                Balance = previous + qty,
                UnitCost = unitCost,
                TotalCost = qty * unitCost,
                Reference = reference,
                LotNo = lotNo,
                SerialNo = serialNo,
                PostedAt = DateTime.UtcNow,
                PostedBy = postedBy
            });

            await _db.SaveChangesAsync();
        }

        // ----------------------------------------------------------------
        // ISSUE STOCK (Outbound — for picks, direct issues)
        // ----------------------------------------------------------------
        public async Task IssueStockAsync(
            Guid warehouseId, Guid binId, Guid productId,
            decimal qty, string reference, string postedBy,
            string? lotNo = null, string? serialNo = null)
        {
            if (qty <= 0) throw new ArgumentException("Issue qty must be positive");

            // Validate available stock
            var balance = await GetAvailableInBinAsync(binId, productId);
            if (balance < qty)
                throw new InvalidOperationException(
                    $"Insufficient stock in bin. Available: {balance}, Requested: {qty}");

            // Consume FIFO layers
            var avgCost = await ConsumeFifoLayersAsync(warehouseId, productId, qty, lotNo);

            // Deduct from bin
            await AdjustBinInventoryAsync(binId, productId, -(int)qty);

            // Upsert balance (reduce qty)
            await UpsertBalanceAsync(warehouseId, binId, productId, -qty, 0, avgCost);

            // Ledger entry
            var previous = await GetCurrentBalanceAsync(warehouseId, productId);
            _db.WmsStockLedger.Add(new WmsStockLedger
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                WarehouseId = warehouseId,
                BinId = binId,
                TxType = "ISSUE",
                QtyIn = 0,
                QtyOut = qty,
                Balance = previous - qty,
                UnitCost = avgCost,
                TotalCost = qty * avgCost,
                Reference = reference,
                LotNo = lotNo,
                SerialNo = serialNo,
                PostedAt = DateTime.UtcNow,
                PostedBy = postedBy
            });

            await _db.SaveChangesAsync();
        }

        // ----------------------------------------------------------------
        // TRANSFER STOCK (Bin to Bin within same warehouse)
        // ----------------------------------------------------------------
        public async Task TransferStockAsync(
            Guid warehouseId, Guid fromBinId, Guid toBinId,
            Guid productId, decimal qty, string reference, string postedBy,
            string? lotNo = null)
        {
            if (qty <= 0) throw new ArgumentException("Transfer qty must be positive");
            if (fromBinId == toBinId) throw new ArgumentException("From and To bins must be different");

            var available = await GetAvailableInBinAsync(fromBinId, productId);
            if (available < qty)
                throw new InvalidOperationException($"Insufficient stock in source bin. Available: {available}");

            // Get cost from FIFO layers
            var layer = await _db.FifoLayers
                .Where(f => f.ProductId == productId && f.WarehouseId == warehouseId && !f.Exhausted)
                .OrderBy(f => f.ReceivedAt)
                .FirstOrDefaultAsync();
            var unitCost = layer?.UnitCost ?? 0;

            // Deduct from source bin
            await AdjustBinInventoryAsync(fromBinId, productId, -(int)qty);
            await UpsertBalanceAsync(warehouseId, fromBinId, productId, -qty, 0, unitCost);

            // Add to target bin
            await AdjustBinInventoryAsync(toBinId, productId, (int)qty);
            await UpsertBalanceAsync(warehouseId, toBinId, productId, qty, 0, unitCost);

            // Two ledger entries: issue from, receive to
            var prevBal = await GetCurrentBalanceAsync(warehouseId, productId);
            _db.WmsStockLedger.Add(new WmsStockLedger
            {
                Id = Guid.NewGuid(), ProductId = productId, WarehouseId = warehouseId,
                BinId = fromBinId, TxType = "TRANSFER_OUT", QtyIn = 0, QtyOut = qty,
                Balance = prevBal, UnitCost = unitCost, TotalCost = qty * unitCost,
                Reference = reference, LotNo = lotNo, PostedAt = DateTime.UtcNow, PostedBy = postedBy
            });
            _db.WmsStockLedger.Add(new WmsStockLedger
            {
                Id = Guid.NewGuid(), ProductId = productId, WarehouseId = warehouseId,
                BinId = toBinId, TxType = "TRANSFER_IN", QtyIn = qty, QtyOut = 0,
                Balance = prevBal, UnitCost = unitCost, TotalCost = qty * unitCost,
                Reference = reference, LotNo = lotNo, PostedAt = DateTime.UtcNow, PostedBy = postedBy
            });

            await _db.SaveChangesAsync();
        }

        // ----------------------------------------------------------------
        // ADJUST STOCK (Variance adjustment — signed qty)
        // ----------------------------------------------------------------
        public async Task AdjustStockAsync(
            Guid warehouseId, Guid productId, Guid? binId,
            decimal qtyAdjust, decimal unitCost, string reference, string postedBy,
            string? lotNo = null)
        {
            if (qtyAdjust == 0) return;

            if (qtyAdjust < 0)
            {
                // Decrease — validate we have enough
                var avail = binId.HasValue
                    ? await GetAvailableInBinAsync(binId.Value, productId)
                    : await GetCurrentBalanceAsync(warehouseId, productId);
                if (avail < Math.Abs(qtyAdjust))
                    throw new InvalidOperationException($"Insufficient stock for downward adjustment. Available: {avail}");
            }

            // Update bin inventory if bin specified
            if (binId.HasValue)
                await AdjustBinInventoryAsync(binId.Value, productId, (int)qtyAdjust);

            // Upsert balance
            await UpsertBalanceAsync(warehouseId, binId, productId, qtyAdjust, 0, unitCost);

            // Update FIFO layers if increase
            if (qtyAdjust > 0)
            {
                _db.FifoLayers.Add(new WmsFifoLayer
                {
                    Id = Guid.NewGuid(), ProductId = productId, WarehouseId = warehouseId,
                    BinId = binId, ReceivedAt = DateTime.UtcNow, LotNo = lotNo,
                    QtyReceived = qtyAdjust, QtyRemaining = qtyAdjust, UnitCost = unitCost,
                    ReceiptRef = reference, Exhausted = false
                });
            }
            else
            {
                await ConsumeFifoLayersAsync(warehouseId, productId, Math.Abs(qtyAdjust), lotNo);
            }

            var prevBal = await GetCurrentBalanceAsync(warehouseId, productId);
            _db.WmsStockLedger.Add(new WmsStockLedger
            {
                Id = Guid.NewGuid(), ProductId = productId, WarehouseId = warehouseId,
                BinId = binId,
                TxType = "ADJUST",
                QtyIn = qtyAdjust > 0 ? qtyAdjust : 0,
                QtyOut = qtyAdjust < 0 ? Math.Abs(qtyAdjust) : 0,
                Balance = prevBal + qtyAdjust,
                UnitCost = unitCost, TotalCost = Math.Abs(qtyAdjust) * unitCost,
                Reference = reference, LotNo = lotNo,
                PostedAt = DateTime.UtcNow, PostedBy = postedBy
            });

            await _db.SaveChangesAsync();
        }

        // ----------------------------------------------------------------
        // HELPERS
        // ----------------------------------------------------------------
        public async Task<decimal> GetCurrentBalanceAsync(Guid warehouseId, Guid productId)
        {
            return await _db.InventoryBalances
                .Where(b => b.WarehouseId == warehouseId && b.ProductId == productId)
                .SumAsync(b => b.QtyOnHand);
        }

        public async Task<decimal> GetAvailableInBinAsync(Guid binId, Guid productId)
        {
            var inv = await _db.Inventories
                .Where(i => i.BinId == binId && i.ProductId == productId)
                .FirstOrDefaultAsync();
            return inv?.Quantity ?? 0;
        }

        private async Task AdjustBinInventoryAsync(Guid binId, Guid productId, int delta)
        {
            var inv = await _db.Inventories
                .Where(i => i.BinId == binId && i.ProductId == productId)
                .FirstOrDefaultAsync();
            if (inv == null)
            {
                inv = new Inventory { Id = Guid.NewGuid(), BinId = binId, ProductId = productId, Quantity = 0 };
                _db.Inventories.Add(inv);
            }
            inv.Quantity += delta;
            if (inv.Quantity < 0) inv.Quantity = 0;
        }

        private async Task UpsertBalanceAsync(
            Guid warehouseId, Guid? binId, Guid productId,
            decimal qtyDelta, decimal reservedDelta, decimal unitCost)
        {
            var bal = await _db.InventoryBalances
                .Where(b => b.WarehouseId == warehouseId && b.ProductId == productId && b.BinId == binId)
                .FirstOrDefaultAsync();
            if (bal == null)
            {
                bal = new InventoryBalance
                {
                    Id = Guid.NewGuid(),
                    ProductId = productId,
                    WarehouseId = warehouseId,
                    BinId = binId,
                    QtyOnHand = 0,
                    QtyReserved = 0,
                    AvgCost = unitCost,
                    LastUpdated = DateTime.UtcNow
                };
                _db.InventoryBalances.Add(bal);
            }
            bal.QtyOnHand += qtyDelta;
            if (bal.QtyOnHand < 0) bal.QtyOnHand = 0;
            bal.QtyReserved += reservedDelta;
            if (bal.QtyReserved < 0) bal.QtyReserved = 0;
            if (unitCost > 0 && bal.QtyOnHand > 0)
                bal.AvgCost = unitCost; // simplified; weighted avg would be ideal
            bal.LastUpdated = DateTime.UtcNow;
        }

        private async Task<decimal> ConsumeFifoLayersAsync(
            Guid warehouseId, Guid productId, decimal qtyToConsume, string? lotFilter = null)
        {
            var layers = await _db.FifoLayers
                .Where(f => f.ProductId == productId && f.WarehouseId == warehouseId && !f.Exhausted)
                .OrderBy(f => f.ReceivedAt)
                .ToListAsync();

            decimal remaining = qtyToConsume;
            decimal totalCost = 0;
            decimal totalQty = 0;

            foreach (var layer in layers)
            {
                if (remaining <= 0) break;
                if (lotFilter != null && layer.LotNo != null && layer.LotNo != lotFilter) continue;

                var take = Math.Min(layer.QtyRemaining, remaining);
                totalCost += take * layer.UnitCost;
                totalQty += take;
                layer.QtyRemaining -= take;
                remaining -= take;
                if (layer.QtyRemaining <= 0) layer.Exhausted = true;
            }

            return totalQty > 0 ? totalCost / totalQty : 0;
        }
    }
}
