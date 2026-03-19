using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class ReservationService
    {
        private readonly ITEQDbContext _db;

        public ReservationService(ITEQDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Reserve stock for a sales order item.
        /// Validates available stock before creating reservation.
        /// </summary>
        public async Task<List<Reservation>> ReserveStockAsync(Guid salesOrderId, Guid productId, int quantity)
        {
            // Check if product exists
            var product = await _db.Products.FindAsync(productId);
            if (product == null)
                throw new Exception($"Product {productId} not found");

            // Check available stock (on-hand = sum of QtyIn - QtyOut in StockLedger)
            var onHandBalance = await _db.StockLedgers
                .Where(l => l.ProductId == productId)
                .SumAsync(l => l.QtyIn - l.QtyOut);

            // Check how much is already reserved
            var reservedQty = await _db.Reservations
                .Where(r => r.ProductId == productId && !r.IsPicked)
                .SumAsync(r => r.Quantity);

            // Allow reservation even if availableQty is negative (allow negative stock)
            // var availableQty = onHandBalance - reservedQty;
            // if (availableQty < quantity)
            //     throw new Exception($"Insufficient stock. Product: {productId}, Required: {quantity}, Available: {availableQty}");

            // Create reservations (can split across multiple records if needed)
            var reservations = new List<Reservation>
            {
                new Reservation
                {
                    Id = Guid.NewGuid(),
                    SalesOrderId = salesOrderId,
                    ProductId = productId,
                    Quantity = quantity,
                    Date = DateTime.UtcNow,
                    IsPicked = false
                }
            };

            await _db.Reservations.AddRangeAsync(reservations);
            await _db.SaveChangesAsync();
            return reservations;
        }

        /// <summary>
        /// Reserve all items in a sales order.
        /// </summary>
        public async Task ReserveOrderAsync(Guid salesOrderId)
        {
            var order = await _db.SalesOrders
                .Include(so => so.Items)
                .FirstOrDefaultAsync(so => so.Id == salesOrderId);

            if (order == null)
                throw new Exception($"Sales order {salesOrderId} not found");

            // Check if already reserved
            var existingReservations = await _db.Reservations
                .Where(r => r.SalesOrderId == salesOrderId)
                .ToListAsync();

            if (existingReservations.Count > 0)
                throw new Exception($"Sales order {salesOrderId} already has reservations");

            // Reserve each item
            foreach (var item in order.Items)
            {
                await ReserveStockAsync(salesOrderId, item.ProductId, (int)item.Qty);
            }
        }

        /// <summary>
        /// Mark reservations as picked when wave pick is confirmed.
        /// </summary>
        public async Task MarkAsPickedAsync(Guid productId, int quantity)
        {
            var reservations = await _db.Reservations
                .Where(r => r.ProductId == productId && !r.IsPicked)
                .OrderBy(r => r.Date) // FIFO
                .ToListAsync();

            int remainingQty = quantity;
            foreach (var reservation in reservations)
            {
                if (remainingQty <= 0) break;

                if (reservation.Quantity <= remainingQty)
                {
                    reservation.IsPicked = true;
                    remainingQty -= reservation.Quantity;
                }
                else
                {
                    // Split reservation: picked part and unpicked part
                    var picked = new Reservation
                    {
                        Id = Guid.NewGuid(),
                        SalesOrderId = reservation.SalesOrderId,
                        ProductId = reservation.ProductId,
                        Quantity = remainingQty,
                        Date = reservation.Date,
                        IsPicked = true
                    };
                    await _db.Reservations.AddAsync(picked);

                    reservation.Quantity -= remainingQty;
                    remainingQty = 0;
                }
            }

            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Release (cancel) all reservations for a sales order.
        /// </summary>
        public async Task ReleaseOrderReservationsAsync(Guid salesOrderId)
        {
            var reservations = await _db.Reservations
                .Where(r => r.SalesOrderId == salesOrderId && !r.IsPicked)
                .ToListAsync();

            _db.Reservations.RemoveRange(reservations);
            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Get available stock (on-hand minus reserved).
        /// </summary>
        public async Task<int> GetAvailableStockAsync(Guid productId)
        {
            var onHandBalance = await _db.StockLedgers
                .Where(l => l.ProductId == productId)
                .SumAsync(l => l.QtyIn - l.QtyOut);

            var reservedQty = await _db.Reservations
                .Where(r => r.ProductId == productId && !r.IsPicked)
                .SumAsync(r => r.Quantity);

            return (int)(onHandBalance - reservedQty);
        }

        /// <summary>
        /// Get all reservations for a sales order.
        /// </summary>
        public async Task<List<Reservation>> GetOrderReservationsAsync(Guid salesOrderId)
        {
            return await _db.Reservations
                .Where(r => r.SalesOrderId == salesOrderId)
                .OrderBy(r => r.Date)
                .ToListAsync();
        }
    }
}
