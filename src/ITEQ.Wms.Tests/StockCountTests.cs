using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;
// FakeDocSeqService now imported from TestHelpers

namespace ITEQ.Wms.Tests
{
    public class StockCountTests
    {
        private WmsDbContext GetDb()
        {
            var opts = new DbContextOptionsBuilder<WmsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new WmsDbContext(opts);
        }

        private StockCountService GetService(WmsDbContext db) =>
            new StockCountService(db, new InventoryService(db), new FakeDocSeqService());

        // ---- Setup helpers ----

        private async Task<(Guid warehouseId, Guid binId, Guid productId)> SeedInventoryBalance(
            WmsDbContext db, decimal qty = 50m, decimal avgCost = 10m)
        {
            var warehouseId = Guid.NewGuid();
            var locationId  = Guid.NewGuid();
            var binId       = Guid.NewGuid();
            var productId   = Guid.NewGuid();

            db.Locations.Add(new Location { Id = locationId, WarehouseId = warehouseId, Name = "L1" });
            db.Bins.Add(new Bin { Id = binId, LocationId = locationId, WarehouseId = warehouseId, Code = "BIN1" });
            db.InventoryBalances.Add(new InventoryBalance
            {
                Id          = Guid.NewGuid(),
                WarehouseId = warehouseId,
                ProductId   = productId,
                BinId       = binId,
                QtyOnHand   = qty,
                AvgCost     = avgCost,
                LastUpdated = DateTime.UtcNow
            });
            db.Inventories.Add(new Inventory
            {
                Id        = Guid.NewGuid(),
                BinId     = binId,
                ProductId = productId,
                Quantity  = (int)qty
            });
            await db.SaveChangesAsync();
            return (warehouseId, binId, productId);
        }

        // ----------------------------------------------------------------
        // CREATE TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task CreateStockCount_ProducesLinesFromInventoryBalances()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SeedInventoryBalance(db, qty: 50);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");

            Assert.Equal("Draft", count.Status);
            Assert.Single(count.Lines);

            var line = count.Lines.First();
            Assert.Equal(product, line.ProductId);
            Assert.Equal(50m, line.QtyExpected);
            Assert.False(line.IsPosted);
        }

        [Fact]
        public async Task CreateStockCount_WithBinFilter_OnlyIncludesSpecifiedBins()
        {
            var db    = GetDb();
            var (warehouse, bin1, product1) = await SeedInventoryBalance(db, qty: 20);

            // Add a second bin/product in same warehouse
            var locationId = db.Bins.First().LocationId;
            var bin2       = Guid.NewGuid();
            var product2   = Guid.NewGuid();
            db.Bins.Add(new Bin { Id = bin2, LocationId = locationId, WarehouseId = warehouse, Code = "BIN2" });
            db.InventoryBalances.Add(new InventoryBalance
            {
                Id = Guid.NewGuid(), WarehouseId = warehouse, ProductId = product2,
                BinId = bin2, QtyOnHand = 30, LastUpdated = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1", binIds: new List<Guid> { bin1 });

            Assert.Single(count.Lines);
            Assert.All(count.Lines, l => Assert.Equal(product1, l.ProductId));
        }

        [Fact]
        public async Task CreateStockCount_GeneratesDocumentNumber()
        {
            var db = GetDb();
            var (warehouse, _, _) = await SeedInventoryBalance(db);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Full", "user1");

            Assert.False(string.IsNullOrEmpty(count.CountNo));
            Assert.StartsWith("COUNT-", count.CountNo);
        }

        // ----------------------------------------------------------------
        // ACTIVATE / FREEZE TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task ActivateAndFreeze_SetsStatusAndFreezesBins()
        {
            var db = GetDb();
            var (warehouse, bin, _) = await SeedInventoryBalance(db, qty: 40);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");

            await svc.ActivateAndFreezeAsync(count.Id);

            var updated = await db.StockCounts.FindAsync(count.Id);
            Assert.Equal("Active", updated!.Status);
            Assert.NotNull(updated.StartedAt);

            var binEntity = await db.Bins.FindAsync(bin);
            Assert.True(binEntity!.IsFrozen);
        }

        [Fact]
        public async Task ActivateAndFreeze_ThrowsIfNotInDraftStatus()
        {
            var db = GetDb();
            var (warehouse, _, _) = await SeedInventoryBalance(db);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");
            await svc.ActivateAndFreezeAsync(count.Id); // now Active

            await Assert.ThrowsAsync<Exception>(() => svc.ActivateAndFreezeAsync(count.Id));
        }

        // ----------------------------------------------------------------
        // RECORD COUNT TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task RecordCount_SetsQtyActualOnLines()
        {
            var db = GetDb();
            var (warehouse, _, _) = await SeedInventoryBalance(db, qty: 50);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");
            await svc.ActivateAndFreezeAsync(count.Id);

            var lineId = count.Lines.First().Id;
            await svc.RecordCountAsync(count.Id, new List<(Guid, decimal)> { (lineId, 48m) });

            var line = await db.StockCountLines.FindAsync(lineId);
            Assert.Equal(48m, line!.QtyActual);
        }

        // ----------------------------------------------------------------
        // POST VARIANCES TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task PostVariances_SetsStatusPosted_AndUnfreezesBins()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SeedInventoryBalance(db, qty: 50m, avgCost: 10m);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");
            await svc.ActivateAndFreezeAsync(count.Id);

            var lineId = count.Lines.First().Id;
            // Record exact match — no variance
            await svc.RecordCountAsync(count.Id, new List<(Guid, decimal)> { (lineId, 50m) });

            await svc.PostVariancesAsync(count.Id, "supervisor");

            var updated = await db.StockCounts.FindAsync(count.Id);
            Assert.Equal("Posted", updated!.Status);
            Assert.NotNull(updated.PostedAt);
            Assert.Equal("supervisor", updated.PostedBy);

            var binEntity = await db.Bins.FindAsync(bin);
            Assert.False(binEntity!.IsFrozen);
        }

        [Fact]
        public async Task PostVariances_WithPositiveVariance_IncreasesBalance()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SeedInventoryBalance(db, qty: 50m, avgCost: 10m);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");
            await svc.ActivateAndFreezeAsync(count.Id);

            var lineId = count.Lines.First().Id;
            // Counted 55, expected 50 → +5 positive variance
            await svc.RecordCountAsync(count.Id, new List<(Guid, decimal)> { (lineId, 55m) });

            await svc.PostVariancesAsync(count.Id, "supervisor");

            var bal = await db.InventoryBalances.FirstAsync(b => b.ProductId == product);
            Assert.Equal(55m, bal.QtyOnHand);
        }

        [Fact]
        public async Task PostVariances_WithNegativeVariance_DecreasesBalance()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SeedInventoryBalance(db, qty: 50m, avgCost: 10m);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");
            await svc.ActivateAndFreezeAsync(count.Id);

            var lineId = count.Lines.First().Id;
            // Counted 44, expected 50 → -6 variance
            await svc.RecordCountAsync(count.Id, new List<(Guid, decimal)> { (lineId, 44m) });

            await svc.PostVariancesAsync(count.Id, "supervisor");

            var bal = await db.InventoryBalances.FirstAsync(b => b.ProductId == product);
            Assert.Equal(44m, bal.QtyOnHand);
        }

        [Fact]
        public async Task PostVariances_ThrowsIfAnyLineHasNoQtyActual()
        {
            var db = GetDb();
            var (warehouse, _, _) = await SeedInventoryBalance(db, qty: 50m);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");
            await svc.ActivateAndFreezeAsync(count.Id);
            // Do NOT record count — QtyActual remains null

            await Assert.ThrowsAsync<Exception>(() => svc.PostVariancesAsync(count.Id, "supervisor"));
        }

        [Fact]
        public async Task PostVariances_VarianceLine_CreatesLedgerEntry()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SeedInventoryBalance(db, qty: 50m, avgCost: 10m);

            var svc   = GetService(db);
            var count = await svc.CreateStockCountAsync(warehouse, "Cycle", "user1");
            await svc.ActivateAndFreezeAsync(count.Id);

            var lineId = count.Lines.First().Id;
            await svc.RecordCountAsync(count.Id, new List<(Guid, decimal)> { (lineId, 60m) }); // +10 variance

            await svc.PostVariancesAsync(count.Id, "supervisor");

            var ledger = db.WmsStockLedger.Where(l => l.TxType == "COUNT_ADJ").ToList();
            Assert.Single(ledger);
            Assert.Equal(10m, ledger[0].QtyIn);
        }
    }
}
