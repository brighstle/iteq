using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class InventoryService
    {
        private readonly ITEQDbContext _db;
        public InventoryService(ITEQDbContext db) => _db = db;

        public async Task<List<Product>> GetAllProductsAsync()
        {
            return await _db.Products.AsNoTracking().ToListAsync();
        }

        public async Task<Guid> AddProductAsync(Product product)
        {
            if (product.Id == Guid.Empty)
                product.Id = Guid.NewGuid();
            _db.Products.Add(product);
            await _db.SaveChangesAsync();
            return product.Id;
        }

        public async Task<int> GetStockOnHandAsync(Guid productId)
        {
            var ledger = await _db.StockLedgers
                .AsNoTracking()
                .Where(l => l.ProductId == productId)
                .ToListAsync();

            return (int)ledger.Sum(l => l.QtyIn - l.QtyOut);
        }

        public async Task<List<StockEntry>> GetFifoLayersAsync(Guid productId)
        {
            return await _db.StockEntries
                .AsNoTracking()
                .Where(e => e.ProductId == productId)
                .OrderBy(e => e.Date)
                .ToListAsync();
        }

        public async Task<Guid> ReceiveStockAsync(Guid productId, int quantity, decimal cost, string reference)
        {
            var entry = new StockEntry
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                Quantity = quantity,
                Cost = cost,
                Reference = reference,
                Date = DateTime.UtcNow
            };
            _db.StockEntries.Add(entry);

            // Post to stock ledger
            var lastBalance = await _db.StockLedgers
                .Where(l => l.ProductId == productId)
                .SumAsync(l => l.QtyIn - l.QtyOut);

            _db.StockLedgers.Add(new StockLedger
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                WarehouseId = Guid.Empty,
                Date = DateTime.UtcNow,
                QtyIn = quantity,
                QtyOut = 0,
                Balance = lastBalance + quantity,
                BranchId = Guid.Empty
            });

            await _db.SaveChangesAsync();
            return entry.Id;
        }
    }
}
