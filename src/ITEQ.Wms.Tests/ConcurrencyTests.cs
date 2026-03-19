using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ITEQ.Wms.Tests
{
    /// <summary>
    /// Baseline concurrency tests to expose race conditions and data integrity issues.
    ///
    /// Purpose: Validates whether the system maintains inventory balance under concurrent
    /// receipt + pick operations. Failures here indicate the need for row versioning,
    /// transaction isolation, or deadlock retry logic (Phase 1A-1D).
    ///
    /// Note: InMemory database is single-threaded, so these tests validate logic
    /// but won't expose actual DB-level race conditions. Real database testing required for production.
    /// </summary>
    public class ConcurrencyTests
    {
        private WmsDbContext GetDb()
        {
            var opts = new DbContextOptionsBuilder<WmsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new WmsDbContext(opts);
        }

        private InventoryService GetInventoryService(WmsDbContext db) =>
            new InventoryService(db);

        /// <summary>
        /// Baseline test: 25 receipt + 25 pick operations run concurrently.
        /// Expected: Final balance = initial (1000) + receipts (25*40) - picks (25*20) = 1500
        ///
        /// If this test FAILS:
        /// - Race condition exists → BLOCKING issue, implement Batch 1A immediately
        /// - Balance != expected → Data corruption under concurrency
        ///
        /// If this test PASSES:
        /// - System appears safe for current load
        /// - But Batch 1A-1D should STILL be implemented (defensive programming)
        /// </summary>
        [Fact]
        public async Task Concurrent_Receives_And_Picks_MaintainDataIntegrity()
        {
            // Arrange
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var locationId = Guid.NewGuid();
            var binId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            // Seed warehouse, location, bin, product
            db.Locations.Add(new Location { Id = locationId, WarehouseId = warehouseId, Name = "L1" });
            db.Bins.Add(new Bin
            {
                Id = binId,
                LocationId = locationId,
                WarehouseId = warehouseId,
                Code = "BIN1",
                CapacityQty = 100000 // Very large to avoid capacity exhaustion
            });
            db.Products.Add(new Product { Id = productId, SKU = "CONC-TEST", Name = "Concurrency Test Product" });

            // Initial inventory balance: 1000 units
            db.InventoryBalances.Add(new InventoryBalance
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId,
                ProductId = productId,
                BinId = binId,
                QtyOnHand = 1000m,
                AvgCost = 10m,
                LastUpdated = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            var service = GetInventoryService(db);

            // Act
            var receiptTasks = new List<Task>();
            var pickTasks = new List<Task>();

            // 25 concurrent receipt operations (each adds 40 units)
            for (int i = 0; i < 25; i++)
            {
                receiptTasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await service.ReceiveStockAsync(
                            warehouseId: warehouseId,
                            binId: binId,
                            productId: productId,
                            qty: 40,
                            unitCost: 10,
                            reference: "Concurrent receipt",
                            postedBy: "test");
                    }
                    catch (Exception ex)
                    {
                        // Log but don't rethrow — concurrency test should handle gracefully
                        System.Diagnostics.Debug.WriteLine($"Receipt failed: {ex.Message}");
                    }
                }));
            }

            // 25 concurrent pick operations (each removes 20 units)
            for (int i = 0; i < 25; i++)
            {
                pickTasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await service.IssueStockAsync(
                            warehouseId: warehouseId,
                            binId: binId,
                            productId: productId,
                            qty: 20,
                            reference: "Concurrent pick",
                            postedBy: "test");
                    }
                    catch (Exception ex)
                    {
                        // Concurrent pick might fail due to race conditions — expected
                        System.Diagnostics.Debug.WriteLine($"Pick failed: {ex.Message}");
                    }
                }));
            }

            // Run all tasks concurrently
            await Task.WhenAll(receiptTasks.Concat(pickTasks));

            // Assert
            var finalBalance = await db.InventoryBalances
                .Where(b => b.ProductId == productId && b.WarehouseId == warehouseId)
                .Select(b => b.QtyOnHand)
                .FirstOrDefaultAsync();

            // Expected: 1000 + (25*40) - (25*20) = 1000 + 1000 - 500 = 1500
            var expectedBalance = 1500m;
            Assert.Equal(expectedBalance, finalBalance);
        }

        /// <summary>
        /// Simpler baseline: Sequential operations to establish expected behavior.
        /// This should ALWAYS pass — validates test setup and service logic.
        /// </summary>
        [Fact]
        public async Task Sequential_Receives_And_Picks_Succeed()
        {
            // Arrange
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var locationId = Guid.NewGuid();
            var binId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            db.Locations.Add(new Location { Id = locationId, WarehouseId = warehouseId, Name = "L1" });
            db.Bins.Add(new Bin
            {
                Id = binId,
                LocationId = locationId,
                WarehouseId = warehouseId,
                Code = "BIN1",
                CapacityQty = 100000
            });
            db.Products.Add(new Product { Id = productId, SKU = "SEQ-TEST", Name = "Sequential Test Product" });

            db.InventoryBalances.Add(new InventoryBalance
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId,
                ProductId = productId,
                BinId = binId,
                QtyOnHand = 1000m,
                AvgCost = 10m,
                LastUpdated = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            var service = GetInventoryService(db);

            // Act — sequential operations
            for (int i = 0; i < 10; i++)
            {
                await service.ReceiveStockAsync(warehouseId, binId, productId, 50, 10, "Sequential receipt", "test");
            }

            for (int i = 0; i < 15; i++)
            {
                await service.IssueStockAsync(warehouseId, binId, productId, 30, "Sequential pick", "test");
            }

            // Assert
            var finalBalance = await db.InventoryBalances
                .Where(b => b.ProductId == productId && b.WarehouseId == warehouseId)
                .Select(b => b.QtyOnHand)
                .FirstOrDefaultAsync();

            // Expected: 1000 + (10*50) - (15*30) = 1000 + 500 - 450 = 1050
            Assert.Equal(1050m, finalBalance);
        }

        /// <summary>
        /// High-load test: 100 concurrent operations to stress-test the system.
        /// This is the "heavy" baseline — if this passes, system can handle moderate load.
        /// </summary>
        [Fact]
        public async Task HighLoad_100Concurrent_Operations()
        {
            // Arrange
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var locationId = Guid.NewGuid();
            var binId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            db.Locations.Add(new Location { Id = locationId, WarehouseId = warehouseId, Name = "L1" });
            db.Bins.Add(new Bin
            {
                Id = binId,
                LocationId = locationId,
                WarehouseId = warehouseId,
                Code = "BIN1",
                CapacityQty = 1000000
            });
            db.Products.Add(new Product { Id = productId, SKU = "HEAVY-TEST", Name = "Heavy Load Test" });

            db.InventoryBalances.Add(new InventoryBalance
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId,
                ProductId = productId,
                BinId = binId,
                QtyOnHand = 10000m,
                AvgCost = 10m,
                LastUpdated = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            var service = GetInventoryService(db);

            // Act — 100 concurrent mixed operations
            var tasks = new List<Task>();

            for (int i = 0; i < 50; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await service.ReceiveStockAsync(warehouseId, binId, productId, 10, 10, "Heavy receipt", "test");
                    }
                    catch { }
                }));
            }

            for (int i = 0; i < 50; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await service.IssueStockAsync(warehouseId, binId, productId, 5, "Heavy pick", "test");
                    }
                    catch { }
                }));
            }

            await Task.WhenAll(tasks);

            // Assert
            var finalBalance = await db.InventoryBalances
                .Where(b => b.ProductId == productId && b.WarehouseId == warehouseId)
                .Select(b => b.QtyOnHand)
                .FirstOrDefaultAsync();

            // Expected: 10000 + (50*10) - (50*5) = 10000 + 500 - 250 = 10250
            Assert.Equal(10250m, finalBalance);
        }
    }
}
