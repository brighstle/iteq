using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Manages stock reservations against WMS sales orders.
    /// Prevents overselling by checking available (on-hand minus reserved) before reserving.
    /// </summary>
    public class ReservationService
    {
        private readonly WmsDbContext _db;

        public ReservationService(WmsDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Reserve <paramref name="qty"/> of a product for a sales order line.
        /// Throws if insufficient available stock.
        /// </summary>
        public async Task<Reservation> ReserveAsync(
            Guid warehouseId, Guid productId, Guid salesOrderId,
            Guid? salesOrderLineId, decimal qty, string reservedBy,
            Guid? preferredBinId = null, string? lotNo = null)
        {
            if (qty <= 0) throw new ArgumentException("Reserve qty must be positive");

            // Check total available across warehouse
            var available = await GetAvailableAsync(warehouseId, productId);
            if (available < qty)
                throw new InvalidOperationException(
                    $"Insufficient available stock. Available: {available}, Requested: {qty}");

            // Find best bin to reserve from (prefer specified, else highest stock)
            Guid? binId = preferredBinId;
            if (!binId.HasValue)
            {
                var bestBin = await _db.InventoryBalances
                    .Where(b => b.WarehouseId == warehouseId && b.ProductId == productId
                                && (b.QtyOnHand - b.QtyReserved) > 0)
                    .OrderByDescending(b => b.QtyOnHand - b.QtyReserved)
                    .FirstOrDefaultAsync();
                binId = bestBin?.BinId;
            }

            // Create reservation record
            var reservation = new Reservation
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                WarehouseId = warehouseId,
                BinId = binId,
                SalesOrderId = salesOrderId,
                SalesOrderLineId = salesOrderLineId,
                QtyReserved = qty,
                LotNo = lotNo,
                Status = "Active",
                ReservedAt = DateTime.UtcNow,
                ReservedBy = reservedBy
            };
            _db.Reservations.Add(reservation);

            // Update inventory balance reserved qty
            var balances = _db.InventoryBalances
                .Where(b => b.WarehouseId == warehouseId && b.ProductId == productId);
            if (binId.HasValue)
                balances = balances.Where(b => b.BinId == binId);

            var bal = await balances.FirstOrDefaultAsync();
            if (bal != null)
            {
                bal.QtyReserved += qty;
                bal.LastUpdated = DateTime.UtcNow;
            }

            // Update sales order line reserved qty
            if (salesOrderLineId.HasValue)
            {
                var line = await _db.SalesOrderLines.FindAsync(salesOrderLineId.Value);
                if (line != null) line.QtyReserved += qty;
            }

            await _db.SaveChangesAsync();
            return reservation;
        }

        /// <summary>
        /// Cancel an active reservation and release the reserved qty back to available.
        /// </summary>
        public async Task CancelReservationAsync(Guid reservationId, string cancelledBy)
        {
            var reservation = await _db.Reservations.FindAsync(reservationId);
            if (reservation == null) throw new Exception("Reservation not found");
            if (reservation.Status != "Active") return; // already cancelled or fulfilled

            reservation.Status = "Cancelled";

            // Release reserved qty from balance
            var bal = await _db.InventoryBalances
                .Where(b => b.WarehouseId == reservation.WarehouseId
                            && b.ProductId == reservation.ProductId
                            && b.BinId == reservation.BinId)
                .FirstOrDefaultAsync();
            if (bal != null)
            {
                bal.QtyReserved = Math.Max(0, bal.QtyReserved - reservation.QtyReserved);
                bal.LastUpdated = DateTime.UtcNow;
            }

            // Release from order line
            if (reservation.SalesOrderLineId.HasValue)
            {
                var line = await _db.SalesOrderLines.FindAsync(reservation.SalesOrderLineId.Value);
                if (line != null)
                    line.QtyReserved = Math.Max(0, line.QtyReserved - reservation.QtyReserved);
            }

            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Mark reservation as fulfilled (after picking/packing).
        /// </summary>
        public async Task FulfillReservationAsync(Guid reservationId)
        {
            var reservation = await _db.Reservations.FindAsync(reservationId);
            if (reservation == null) throw new Exception("Reservation not found");
            if (reservation.Status != "Active") return;

            reservation.Status = "Fulfilled";

            // Remove from reserved qty
            var bal = await _db.InventoryBalances
                .Where(b => b.WarehouseId == reservation.WarehouseId
                            && b.ProductId == reservation.ProductId
                            && b.BinId == reservation.BinId)
                .FirstOrDefaultAsync();
            if (bal != null)
            {
                bal.QtyReserved = Math.Max(0, bal.QtyReserved - reservation.QtyReserved);
                bal.LastUpdated = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Get available (on-hand minus reserved) qty across all bins in a warehouse for a product.
        /// </summary>
        public async Task<decimal> GetAvailableAsync(Guid warehouseId, Guid productId)
        {
            var result = await _db.InventoryBalances
                .Where(b => b.WarehouseId == warehouseId && b.ProductId == productId)
                .SumAsync(b => b.QtyOnHand - b.QtyReserved);
            return Math.Max(0, result);
        }
    }
}
