using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ITEQ.Wms.Tests
{
    public class WavePickingTests
    {
        private WmsDbContext GetDb()
        {
            var opts = new DbContextOptionsBuilder<WmsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new WmsDbContext(opts);
        }

        private Wave SetupWaveWithLines(WmsDbContext db, Guid warehouseId, Guid productId, decimal requiredQty)
        {
            var wave = new Wave
            {
                Id = Guid.NewGuid(),
                WaveNo = "WVE-00000001",
                WarehouseId = warehouseId,
                Status = "Released",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            };
            var line = new WaveLine
            {
                Id = Guid.NewGuid(),
                WaveId = wave.Id,
                ProductId = productId,
                Sku = "SKU001",
                Uom = "EACH",
                RequiredQty = requiredQty,
                PickedQty = 0
            };
            wave.Lines.Add(line);
            db.Waves.Add(wave);
            db.SaveChanges();
            return wave;
        }

        [Fact]
        public async Task WavePickingService_SingleArgConstructor_Compiles()
        {
            // Verifies constructor fix — WavePlannerService(db) now works (test-only overload)
            var db = GetDb();
            var svc = new WavePlannerService(db); // must not throw
            Assert.NotNull(svc);
        }

        [Fact]
        public async Task ReleaseWave_ChangesStatusToReleased()
        {
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var wave = new Wave
            {
                Id = Guid.NewGuid(),
                WaveNo = "WVE-T1",
                WarehouseId = warehouseId,
                Status = "Draft",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            };
            db.Waves.Add(wave);
            await db.SaveChangesAsync();

            var svc = new WavePickingService(db, null!);
            await svc.ReleaseWaveAsync(wave.Id, "tester");

            var updated = await db.Waves.FindAsync(wave.Id);
            Assert.Equal("Released", updated!.Status);
            Assert.Equal("tester", updated.ReleasedBy);
        }

        [Fact]
        public async Task ConfirmPick_Cannot_OverPickBeyondRequiredQty()
        {
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            // Setup location + bin
            var location = new Location { Id = Guid.NewGuid(), WarehouseId = warehouseId, Name = "L1" };
            db.Locations.Add(location);
            var bin = new Bin { Id = Guid.NewGuid(), LocationId = location.Id, WarehouseId = warehouseId, Code = "B1" };
            db.Bins.Add(bin);

            // Inventory in bin
            db.Inventories.Add(new Inventory { Id = Guid.NewGuid(), BinId = bin.Id, ProductId = productId, Quantity = 100 });

            var wave = SetupWaveWithLines(db, warehouseId, productId, requiredQty: 10);
            await db.SaveChangesAsync();

            var svc = new WavePickingService(db, null!);
            var picks = new List<WavePick>
            {
                new() { Id = Guid.NewGuid(), WaveId = wave.Id, BinId = bin.Id, ProductId = productId, Qty = 15, PickedAt = DateTime.UtcNow, PickerUserId = Guid.NewGuid() }
            };

            // Should throw because pick qty (15) > required (10)
            await Assert.ThrowsAsync<Exception>(() => svc.ConfirmPickAsync(wave.Id, picks, warehouseId, Guid.NewGuid()));
        }

        [Fact]
        public async Task ConfirmPick_Cannot_PickFromFrozenBin()
        {
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var location = new Location { Id = Guid.NewGuid(), WarehouseId = warehouseId, Name = "L2" };
            db.Locations.Add(location);
            var frozenBin = new Bin { Id = Guid.NewGuid(), LocationId = location.Id, WarehouseId = warehouseId, Code = "FROZEN", IsFrozen = true };
            db.Bins.Add(frozenBin);
            db.Inventories.Add(new Inventory { Id = Guid.NewGuid(), BinId = frozenBin.Id, ProductId = productId, Quantity = 50 });

            var wave = SetupWaveWithLines(db, warehouseId, productId, 5);
            await db.SaveChangesAsync();

            var svc = new WavePickingService(db, null!);
            var picks = new List<WavePick>
            {
                new() { Id = Guid.NewGuid(), WaveId = wave.Id, BinId = frozenBin.Id, ProductId = productId, Qty = 5, PickedAt = DateTime.UtcNow, PickerUserId = Guid.NewGuid() }
            };

            await Assert.ThrowsAsync<Exception>(() => svc.ConfirmPickAsync(wave.Id, picks, warehouseId, Guid.NewGuid()));
        }

        [Fact]
        public async Task ConfirmPick_InsufficientStock_ThrowsException()
        {
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var location = new Location { Id = Guid.NewGuid(), WarehouseId = warehouseId, Name = "L3" };
            db.Locations.Add(location);
            var bin = new Bin { Id = Guid.NewGuid(), LocationId = location.Id, WarehouseId = warehouseId, Code = "B3" };
            db.Bins.Add(bin);
            db.Inventories.Add(new Inventory { Id = Guid.NewGuid(), BinId = bin.Id, ProductId = productId, Quantity = 3 });

            var wave = SetupWaveWithLines(db, warehouseId, productId, 10);
            await db.SaveChangesAsync();

            var svc = new WavePickingService(db, null!);
            var picks = new List<WavePick>
            {
                new() { Id = Guid.NewGuid(), WaveId = wave.Id, BinId = bin.Id, ProductId = productId, Qty = 5, PickedAt = DateTime.UtcNow, PickerUserId = Guid.NewGuid() }
            };

            await Assert.ThrowsAsync<Exception>(() => svc.ConfirmPickAsync(wave.Id, picks, warehouseId, Guid.NewGuid()));
        }
    }
}
