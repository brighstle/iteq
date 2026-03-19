using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class WmsService
    {
        private readonly ITEQDbContext _db;
        public WmsService(ITEQDbContext db) => _db = db;

        public async Task<Guid> AddWarehouseAsync(ITEQ.Server.Domain.Entities.Warehouse warehouse)
        {
            _db.Warehouses.Add(warehouse);
            await _db.SaveChangesAsync();
            return warehouse.Id;
        }

        public async Task<Guid> AddBinAsync(ITEQ.Server.Domain.Entities.Bin bin)
        {
            _db.Bins.Add(bin);
            await _db.SaveChangesAsync();
            return bin.Id;
        }

        public async Task<Guid> TransferStockAsync(StockTransfer transfer, Guid branchId)
        {
            // Validate source warehouse has sufficient stock
            var sourceBalance = await _db.StockLedgers
                .Where(l => l.ProductId == transfer.ProductId && l.WarehouseId == transfer.FromWarehouseId)
                .SumAsync(l => l.QtyIn - l.QtyOut);

            if (sourceBalance < transfer.Quantity)
                throw new Exception($"Insufficient stock in source warehouse. Available: {sourceBalance}, Required: {transfer.Quantity}");

            // Record the transfer
            transfer.Date = DateTime.UtcNow;
            _db.Add(transfer);

            // Post QtyOut to source warehouse ledger
            var sourceQtyOutEntry = new StockLedger
            {
                Id = Guid.NewGuid(),
                ProductId = transfer.ProductId,
                WarehouseId = transfer.FromWarehouseId,
                BinId = transfer.FromBinId,
                Date = DateTime.UtcNow,
                QtyIn = 0,
                QtyOut = transfer.Quantity,
                Balance = sourceBalance - transfer.Quantity,
                BranchId = branchId
            };
            _db.StockLedgers.Add(sourceQtyOutEntry);

            // Post QtyIn to destination warehouse ledger
            var destBalance = await _db.StockLedgers
                .Where(l => l.ProductId == transfer.ProductId && l.WarehouseId == transfer.ToWarehouseId)
                .SumAsync(l => l.QtyIn - l.QtyOut);

            var destQtyInEntry = new StockLedger
            {
                Id = Guid.NewGuid(),
                ProductId = transfer.ProductId,
                WarehouseId = transfer.ToWarehouseId,
                BinId = transfer.ToBinId,
                Date = DateTime.UtcNow,
                QtyIn = transfer.Quantity,
                QtyOut = 0,
                Balance = destBalance + transfer.Quantity,
                BranchId = branchId
            };
            _db.StockLedgers.Add(destQtyInEntry);

            await _db.SaveChangesAsync();
            return transfer.Id;
        }

        public async Task<List<ITEQ.Server.Domain.Entities.Warehouse>> GetWarehousesAsync() => await _db.Warehouses.AsNoTracking().ToListAsync();
        public async Task<List<ITEQ.Server.Domain.Entities.Bin>> GetBinsAsync(Guid warehouseId) => await _db.Bins.AsNoTracking().Where(b => b.WarehouseId == warehouseId).ToListAsync();
    }
}
