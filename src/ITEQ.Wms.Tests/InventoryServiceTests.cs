using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ITEQ.Wms.Tests
{
    public class InventoryServiceTests
    {
        private WmsDbContext GetDb()
        {
            var opts = new DbContextOptionsBuilder<WmsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new WmsDbContext(opts);
        }

        private async Task<(Guid warehouseId, Guid binId, Guid productId)> SetupBasicInventory(
            WmsDbContext db, int qty = 100, decimal unitCost = 10m)
        {
            var warehouseId = Guid.NewGuid();
            var locationId = Guid.NewGuid();
            db.Locations.Add(new Location { Id = locationId, WarehouseId = warehouseId, Name = "L1" });
            var binId = Guid.NewGuid();
            db.Bins.Add(new Bin { Id = binId, LocationId = locationId, WarehouseId = warehouseId, Code = "B1" });
            await db.SaveChangesAsync();

            var productId = Guid.NewGuid();
            var svc = new InventoryService(db);
            await svc.ReceiveStockAsync(warehouseId, binId, productId, qty, unitCost, "TEST-RECEIVE", "test");
            return (warehouseId, binId, productId);
        }

        // ----------------------------------------------------------------
        // RECEIVE TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task ReceiveStock_CreatesLedgerEntry_WithCorrectBalance()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 50, unitCost: 20m);

            var ledger = db.WmsStockLedger.Where(l => l.ProductId == product).ToList();
            Assert.Single(ledger);
            Assert.Equal("RECEIVE", ledger[0].TxType);
            Assert.Equal(50m, ledger[0].QtyIn);
            Assert.Equal(0m, ledger[0].QtyOut);
            Assert.Equal(50m, ledger[0].Balance);
            Assert.Equal(20m, ledger[0].UnitCost);
        }

        [Fact]
        public async Task ReceiveStock_UpdatesBinInventory()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 30, unitCost: 15m);

            var inv = db.Inventories.First(i => i.BinId == bin && i.ProductId == product);
            Assert.Equal(30, inv.Quantity);
        }

        [Fact]
        public async Task ReceiveStock_CreatesFifoLayer()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 25, unitCost: 8m);

            var layer = db.FifoLayers.First(f => f.ProductId == product);
            Assert.Equal(25m, layer.QtyReceived);
            Assert.Equal(25m, layer.QtyRemaining);
            Assert.False(layer.Exhausted);
        }

        [Fact]
        public async Task ReceiveStock_UpsertInventoryBalance_Correctly()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 40, unitCost: 5m);

            var svc = new InventoryService(db);
            // Receive more stock
            await svc.ReceiveStockAsync(warehouse, bin, product, 10, 5m, "TEST-RECEIVE-2", "test");

            var balance = db.InventoryBalances.First(b => b.ProductId == product && b.WarehouseId == warehouse);
            Assert.Equal(50m, balance.QtyOnHand);
        }

        // ----------------------------------------------------------------
        // ISSUE TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task IssueStock_DeductsFromBinAndBalance()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 100, unitCost: 10m);

            var svc = new InventoryService(db);
            await svc.IssueStockAsync(warehouse, bin, product, 30, "ISSUE-REF", "test");

            var inv = db.Inventories.First(i => i.BinId == bin && i.ProductId == product);
            Assert.Equal(70, inv.Quantity);

            var balance = db.InventoryBalances.First(b => b.ProductId == product && b.WarehouseId == warehouse);
            Assert.Equal(70m, balance.QtyOnHand);
        }

        [Fact]
        public async Task IssueStock_ConsumesOldestFifoLayerFirst()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 50, unitCost: 10m);

            var svc = new InventoryService(db);
            // Receive cheaper batch second (FIFO: first batch at 10, second at 5)
            await svc.ReceiveStockAsync(warehouse, bin, product, 50, 5m, "BATCH-2", "test");

            // Issue 60: should fully exhaust first batch (50) and take 10 from second
            await svc.IssueStockAsync(warehouse, bin, product, 60, "OUT", "test");

            var exhaustedLayers = db.FifoLayers.Where(f => f.ProductId == product && f.Exhausted).ToList();
            Assert.Single(exhaustedLayers); // The first layer should be exhausted

            var remainingLayer = db.FifoLayers.First(f => f.ProductId == product && !f.Exhausted);
            Assert.Equal(40m, remainingLayer.QtyRemaining); // 50 - 10 = 40 remaining in second batch
        }

        [Fact]
        public async Task IssueStock_ThrowsWhenInsufficientStock()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 10, unitCost: 10m);

            var svc = new InventoryService(db);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                svc.IssueStockAsync(warehouse, bin, product, 20, "OVER-ISSUE", "test"));
        }

        // ----------------------------------------------------------------
        // TRANSFER TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task TransferStock_MovesStockBetweenBins()
        {
            var db = GetDb();
            var (warehouse, sourceBin, product) = await SetupBasicInventory(db, qty: 100, unitCost: 10m);

            // Create a destination bin
            var locationId = db.Bins.First(b => b.Id == sourceBin).LocationId;
            var destBin = Guid.NewGuid();
            db.Bins.Add(new Bin { Id = destBin, LocationId = locationId, WarehouseId = warehouse, Code = "DEST" });
            await db.SaveChangesAsync();

            var svc = new InventoryService(db);
            await svc.TransferStockAsync(warehouse, sourceBin, destBin, product, 40, "TRANSFER", "test");

            var srcInv = db.Inventories.First(i => i.BinId == sourceBin && i.ProductId == product);
            Assert.Equal(60, srcInv.Quantity);

            var destInv = db.Inventories.First(i => i.BinId == destBin && i.ProductId == product);
            Assert.Equal(40, destInv.Quantity);
        }

        [Fact]
        public async Task TransferStock_CreatesTwoLedgerEntries()
        {
            var db = GetDb();
            var (warehouse, sourceBin, product) = await SetupBasicInventory(db, qty: 50, unitCost: 10m);

            var locationId = db.Bins.First(b => b.Id == sourceBin).LocationId;
            var destBin = Guid.NewGuid();
            db.Bins.Add(new Bin { Id = destBin, LocationId = locationId, WarehouseId = warehouse, Code = "DEST2" });
            await db.SaveChangesAsync();

            var svc = new InventoryService(db);
            await svc.TransferStockAsync(warehouse, sourceBin, destBin, product, 20, "T", "user");

            var ledger = db.WmsStockLedger.Where(l => l.Reference == "T").ToList();
            Assert.Equal(2, ledger.Count);
            Assert.Contains(ledger, l => l.TxType == "TRANSFER_OUT");
            Assert.Contains(ledger, l => l.TxType == "TRANSFER_IN");
        }

        // ----------------------------------------------------------------
        // ADJUST TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task AdjustStock_PositiveIncreasesBalance()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 50, unitCost: 10m);

            var svc = new InventoryService(db);
            await svc.AdjustStockAsync(warehouse, product, bin, 20, 10m, "ADJ+", "test");

            var balance = db.InventoryBalances.First(b => b.ProductId == product && b.WarehouseId == warehouse);
            Assert.Equal(70m, balance.QtyOnHand);
        }

        [Fact]
        public async Task AdjustStock_NegativeDecreasesBalance()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 50, unitCost: 10m);

            var svc = new InventoryService(db);
            await svc.AdjustStockAsync(warehouse, product, bin, -15, 10m, "ADJ-", "test");

            var balance = db.InventoryBalances.First(b => b.ProductId == product && b.WarehouseId == warehouse);
            Assert.Equal(35m, balance.QtyOnHand);
        }

        [Fact]
        public async Task AdjustStock_DownwardBeyondBalance_Throws()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 10, unitCost: 10m);

            var svc = new InventoryService(db);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                svc.AdjustStockAsync(warehouse, product, bin, -50, 10m, "OVER-ADJ", "test"));
        }

        // ----------------------------------------------------------------
        // LEDGER APPEND-ONLY TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task StockLedger_IsAppendOnly_NeverUpdated()
        {
            var db = GetDb();
            var (warehouse, bin, product) = await SetupBasicInventory(db, qty: 100, unitCost: 10m);
            var svc = new InventoryService(db);
            await svc.IssueStockAsync(warehouse, bin, product, 30, "ISSUE1", "u");
            await svc.IssueStockAsync(warehouse, bin, product, 20, "ISSUE2", "u");

            // Three entries total: 1 RECEIVE + 2 ISSUE
            Assert.Equal(3, db.WmsStockLedger.Count(l => l.ProductId == product));

            // Entries are never updated — check they all have PostedAt
            var entries = db.WmsStockLedger.Where(l => l.ProductId == product).ToList();
            Assert.All(entries, e => Assert.True(e.PostedAt > DateTime.MinValue));
        }
    }
}
