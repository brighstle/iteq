using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    public class WavePickingService
    {
        private readonly WmsDbContext _db;
        private readonly ITEQDbContext _serverDb;

        public WavePickingService(WmsDbContext db, ITEQDbContext serverDb)
        {
            _db = db;
            _serverDb = serverDb;
        }

        public async Task ReleaseWaveAsync(Guid waveId, string user)
        {
            var wave = await _db.Waves.FindAsync(waveId);
            if (wave == null) throw new Exception("Wave not found");
            if (wave.Status != "Draft") throw new Exception("Wave not in Draft status");
            wave.Status = "Released";
            wave.ReleasedAt = DateTime.UtcNow;
            wave.ReleasedBy = user;
            await _db.SaveChangesAsync();
        }

        public async Task ConfirmPickAsync(Guid waveId, List<ITEQ.Wms.Domain.Entities.WavePick> picks, Guid warehouseId, Guid branchId)
        {
            // Comprehensive stock validation before confirming picks
            var wave = await _db.Waves.FindAsync(waveId);
            if (wave == null) throw new Exception("Wave not found");

            var waveLines = await _db.WaveLines.Where(l => l.WaveId == waveId).ToListAsync();

            // Validation phase: Check all picks before making any changes
            foreach (var pick in picks)
            {
                // 1. Validate wave line exists for this product
                var line = waveLines.FirstOrDefault(l => l.ProductId == pick.ProductId && l.WaveId == waveId);
                if (line == null)
                    throw new Exception($"No wave line for product {pick.ProductId} in wave {waveId}");

                // 2. Prevent over-picking beyond required quantity
                if (line.PickedQty + pick.Qty > line.RequiredQty)
                    throw new Exception($"Cannot over-pick product {pick.ProductId}. Required: {line.RequiredQty}, Already picked: {line.PickedQty}, Attempting: {pick.Qty}");

                // 3. Validate bin exists and belongs to warehouse
                var bin = await _db.Bins.FindAsync(pick.BinId);
                if (bin == null)
                    throw new Exception($"Bin {pick.BinId} not found");

                if (bin.IsFrozen)
                    throw new Exception($"Bin {bin.Code} is frozen and cannot be used for picking");

                var binLocation = await _db.Locations
                    .Where(l => l.Id == bin.LocationId && l.WarehouseId == warehouseId)
                    .FirstOrDefaultAsync();

                if (binLocation == null)
                    throw new Exception($"Bin {pick.BinId} does not belong to warehouse {warehouseId}");

                // 4. Validate on-hand inventory in the bin
                var inventory = await _db.Inventories
                    .Where(i => i.BinId == pick.BinId && i.ProductId == pick.ProductId)
                    .FirstOrDefaultAsync();

                if (inventory == null || inventory.Quantity < pick.Qty)
                {
                    var availableQty = inventory?.Quantity ?? 0;
                    throw new Exception($"Insufficient inventory in bin {bin.Code}. Product: {pick.ProductId}, Required: {pick.Qty}, Available: {availableQty}");
                }

                // 5. If product has lot/serial control, validate lot/serial number exists
                if (line.SerialControlled && string.IsNullOrEmpty(pick.SerialNo))
                    throw new Exception($"Product {pick.ProductId} requires serial number tracking");

                if (!string.IsNullOrEmpty(line.LotNo) && string.IsNullOrEmpty(pick.LotNo))
                    throw new Exception($"Product {pick.ProductId} requires lot number tracking");

                // Validate lot/serial numbers are in the inventory
                if (!string.IsNullOrEmpty(pick.LotNo))
                {
                    var lotExists = await _db.LotNumbers
                        .Where(l => l.InventoryId == inventory.Id && l.Lot == pick.LotNo)
                        .AnyAsync();

                    if (!lotExists)
                        throw new Exception($"Lot {pick.LotNo} not found in bin {bin.Code} for product {pick.ProductId}");
                }

                if (!string.IsNullOrEmpty(pick.SerialNo))
                {
                    var serialExists = await _db.SerialNumbers
                        .Where(s => s.InventoryId == inventory.Id && s.Serial == pick.SerialNo)
                        .AnyAsync();

                    if (!serialExists)
                        throw new Exception($"Serial {pick.SerialNo} not found in bin {bin.Code} for product {pick.ProductId}");
                }
            }

            // All validations passed - confirm picks and update inventory
            foreach (var pick in picks)
            {
                var line = waveLines.FirstOrDefault(l => l.ProductId == pick.ProductId && l.WaveId == waveId);
                line.PickedQty += pick.Qty;

                // Record WavePick
                pick.PickedAt = DateTime.UtcNow;
                await _db.WavePicks.AddAsync(pick);

                // Deduct from bin inventory
                var inventory = await _db.Inventories
                    .Where(i => i.BinId == pick.BinId && i.ProductId == pick.ProductId)
                    .FirstOrDefaultAsync();

                if (inventory != null)
                {
                    inventory.Quantity -= (int)pick.Qty;
                    _db.Inventories.Update(inventory);
                }

                // Post stock ledger entry (QtyOut) to Server database for GL posting
                var previousBalance = await _serverDb.StockLedgers
                    .Where(l => l.ProductId == pick.ProductId && l.WarehouseId == warehouseId)
                    .SumAsync(l => l.QtyIn - l.QtyOut);

                var ledgerEntry = new StockLedger
                {
                    Id = Guid.NewGuid(),
                    ProductId = pick.ProductId,
                    WarehouseId = warehouseId,
                    BinId = pick.BinId,
                    Date = DateTime.UtcNow,
                    QtyIn = 0,
                    QtyOut = pick.Qty,
                    Balance = previousBalance - pick.Qty,
                    BranchId = branchId
                };

                _serverDb.StockLedgers.Add(ledgerEntry);
            }

            await _db.SaveChangesAsync();
            await _serverDb.SaveChangesAsync();
        }
    }
}
