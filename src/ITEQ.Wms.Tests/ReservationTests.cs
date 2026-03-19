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
    public class ReservationTests
    {
        private WmsDbContext GetDb()
        {
            var opts = new DbContextOptionsBuilder<WmsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new WmsDbContext(opts);
        }

        private async Task<(Guid warehouseId, Guid binId, Guid productId, InventoryBalance balance)>
            SeedBalance(WmsDbContext db, decimal onHand = 100m, decimal reserved = 0m)
        {
            var warehouseId = Guid.NewGuid();
            var binId       = Guid.NewGuid();
            var productId   = Guid.NewGuid();

            var balance = new InventoryBalance
            {
                Id          = Guid.NewGuid(),
                WarehouseId = warehouseId,
                ProductId   = productId,
                BinId       = binId,
                QtyOnHand   = onHand,
                QtyReserved = reserved,
                LastUpdated = DateTime.UtcNow
            };
            db.InventoryBalances.Add(balance);
            await db.SaveChangesAsync();
            return (warehouseId, binId, productId, balance);
        }

        // ----------------------------------------------------------------
        // RESERVE TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task Reserve_CreatesReservationWithActiveStatus()
        {
            var db = GetDb();
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 100m);

            var svc       = new ReservationService(db);
            var orderId   = Guid.NewGuid();
            var result    = await svc.ReserveAsync(warehouse, product, orderId, null, 30m, "user1", bin);

            Assert.NotNull(result);
            Assert.Equal("Active", result.Status);
            Assert.Equal(30m, result.QtyReserved);
            Assert.Equal(product, result.ProductId);
            Assert.Equal(orderId, result.SalesOrderId);
        }

        [Fact]
        public async Task Reserve_UpdatesInventoryBalanceQtyReserved()
        {
            var db = GetDb();
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 100m);

            var svc     = new ReservationService(db);
            var orderId = Guid.NewGuid();
            await svc.ReserveAsync(warehouse, product, orderId, null, 25m, "user1", bin);

            var bal = await db.InventoryBalances.FirstAsync(b => b.ProductId == product);
            Assert.Equal(25m, bal.QtyReserved);
        }

        [Fact]
        public async Task Reserve_ThrowsWhenInsufficientAvailableStock()
        {
            var db = GetDb();
            // seed 50 on-hand, 40 already reserved → only 10 available
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 50m, reserved: 40m);

            var svc     = new ReservationService(db);
            var orderId = Guid.NewGuid();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                svc.ReserveAsync(warehouse, product, orderId, null, 20m, "user1", bin));
        }

        [Fact]
        public async Task Reserve_MultipleReservationsReduceAvailable()
        {
            var db = GetDb();
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 60m);

            var svc = new ReservationService(db);
            await svc.ReserveAsync(warehouse, product, Guid.NewGuid(), null, 25m, "user1", bin);
            await svc.ReserveAsync(warehouse, product, Guid.NewGuid(), null, 25m, "user2", bin);

            var available = await svc.GetAvailableAsync(warehouse, product);
            Assert.Equal(10m, available); // 60 - 25 - 25 = 10
        }

        // ----------------------------------------------------------------
        // CANCEL RESERVATION TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task CancelReservation_SetsStatusCancelled_ReleasesQtyReserved()
        {
            var db = GetDb();
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 100m);

            var svc     = new ReservationService(db);
            var orderId = Guid.NewGuid();
            var res     = await svc.ReserveAsync(warehouse, product, orderId, null, 30m, "user1", bin);

            await svc.CancelReservationAsync(res.Id, "manager");

            var updated = await db.Reservations.FindAsync(res.Id);
            Assert.Equal("Cancelled", updated!.Status);

            var bal = await db.InventoryBalances.FirstAsync(b => b.ProductId == product);
            Assert.Equal(0m, bal.QtyReserved);
        }

        [Fact]
        public async Task CancelReservation_IsIdempotent_WhenAlreadyCancelled()
        {
            var db = GetDb();
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 100m);

            var svc     = new ReservationService(db);
            var res     = await svc.ReserveAsync(warehouse, product, Guid.NewGuid(), null, 10m, "user", bin);

            await svc.CancelReservationAsync(res.Id, "mgr"); // first cancel
            await svc.CancelReservationAsync(res.Id, "mgr"); // second — must not throw

            var bal = await db.InventoryBalances.FirstAsync(b => b.ProductId == product);
            Assert.Equal(0m, bal.QtyReserved); // not negative
        }

        // ----------------------------------------------------------------
        // FULFILL RESERVATION TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task FulfillReservation_SetsStatusFulfilled_ReleasesQtyReserved()
        {
            var db = GetDb();
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 100m);

            var svc     = new ReservationService(db);
            var res     = await svc.ReserveAsync(warehouse, product, Guid.NewGuid(), null, 40m, "user", bin);

            await svc.FulfillReservationAsync(res.Id);

            var updated = await db.Reservations.FindAsync(res.Id);
            Assert.Equal("Fulfilled", updated!.Status);

            var bal = await db.InventoryBalances.FirstAsync(b => b.ProductId == product);
            Assert.Equal(0m, bal.QtyReserved);
        }

        [Fact]
        public async Task FulfillReservation_IsIdempotent_WhenAlreadyFulfilled()
        {
            var db = GetDb();
            var (warehouse, bin, product, _) = await SeedBalance(db, onHand: 100m);

            var svc     = new ReservationService(db);
            var res     = await svc.ReserveAsync(warehouse, product, Guid.NewGuid(), null, 15m, "user", bin);

            await svc.FulfillReservationAsync(res.Id);
            await svc.FulfillReservationAsync(res.Id); // should not throw

            var updated = await db.Reservations.FindAsync(res.Id);
            Assert.Equal("Fulfilled", updated!.Status);
        }

        // ----------------------------------------------------------------
        // GET AVAILABLE TESTS
        // ----------------------------------------------------------------
        [Fact]
        public async Task GetAvailable_ReturnsOnHandMinusReserved()
        {
            var db = GetDb();
            var (warehouse, _, product, _) = await SeedBalance(db, onHand: 80m, reserved: 30m);

            var svc       = new ReservationService(db);
            var available = await svc.GetAvailableAsync(warehouse, product);

            Assert.Equal(50m, available);
        }

        [Fact]
        public async Task GetAvailable_ReturnsZero_WhenNoStock()
        {
            var db  = GetDb();
            var svc = new ReservationService(db);

            var available = await svc.GetAvailableAsync(Guid.NewGuid(), Guid.NewGuid());
            Assert.Equal(0m, available);
        }

        [Fact]
        public async Task GetAvailable_SumsAcrossMultipleBins()
        {
            var db          = GetDb();
            var warehouseId = Guid.NewGuid();
            var productId   = Guid.NewGuid();

            db.InventoryBalances.AddRange(
                new InventoryBalance { Id = Guid.NewGuid(), WarehouseId = warehouseId, ProductId = productId, BinId = Guid.NewGuid(), QtyOnHand = 50, QtyReserved = 10, LastUpdated = DateTime.UtcNow },
                new InventoryBalance { Id = Guid.NewGuid(), WarehouseId = warehouseId, ProductId = productId, BinId = Guid.NewGuid(), QtyOnHand = 70, QtyReserved = 20, LastUpdated = DateTime.UtcNow });
            await db.SaveChangesAsync();

            var svc       = new ReservationService(db);
            var available = await svc.GetAvailableAsync(warehouseId, productId);

            Assert.Equal(90m, available); // (50-10) + (70-20) = 40 + 50 = 90
        }
    }
}
