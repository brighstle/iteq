using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/sales-orders")]
    [Authorize]
    public class WmsSalesOrdersController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly ReservationService _reservations;
        private readonly DocumentSequenceService _docSeq;

        public WmsSalesOrdersController(WmsDbContext db, ReservationService reservations, DocumentSequenceService docSeq)
        {
            _db = db;
            _reservations = reservations;
            _docSeq = docSeq;
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] Guid? warehouseId, [FromQuery] string? status)
        {
            var q = _db.SalesOrders.Include(o => o.Lines).AsQueryable();
            if (warehouseId.HasValue) q = q.Where(o => o.WarehouseId == warehouseId.Value);
            if (!string.IsNullOrEmpty(status)) q = q.Where(o => o.Status == status);
            return Ok(await q.OrderByDescending(o => o.CreatedAt).ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var order = await _db.SalesOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id);
            return order == null ? NotFound() : Ok(order);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] WmsSalesOrder body)
        {
            var orderNo = await _docSeq.NextAsync("SALESORDER");
            var order = new WmsSalesOrder
            {
                Id = Guid.NewGuid(),
                OrderNo = orderNo,
                ErpOrderId = body.ErpOrderId,
                WarehouseId = body.WarehouseId,
                CustomerId = body.CustomerId,
                CustomerRef = body.CustomerRef,
                OrderDate = body.OrderDate == default ? DateTime.UtcNow : body.OrderDate,
                RequiredDate = body.RequiredDate,
                Status = "Open",
                RouteCode = body.RouteCode,
                CreatedBy = User.Identity?.Name ?? "system",
                CreatedAt = DateTime.UtcNow
            };

            foreach (var line in body.Lines)
            {
                order.Lines.Add(new WmsSalesOrderLine
                {
                    Id = Guid.NewGuid(),
                    SalesOrderId = order.Id,
                    ProductId = line.ProductId,
                    Sku = line.Sku,
                    Uom = line.Uom ?? "EACH",
                    QtyOrdered = line.QtyOrdered,
                    QtyReserved = 0,
                    QtyPicked = 0,
                    QtyPacked = 0,
                    UnitPrice = line.UnitPrice
                });
            }

            _db.SalesOrders.Add(order);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
        }

        /// <summary>
        /// Auto-reserve all lines in the sales order.
        /// Returns reservation summary.
        /// </summary>
        [HttpPost("{id}/reserve")]
        public async Task<IActionResult> ReserveAll(Guid id)
        {
            var order = await _db.SalesOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            if (order.Status == "Cancelled") return BadRequest("Cannot reserve a cancelled order");

            var user = User.Identity?.Name ?? "system";
            var results = new System.Collections.Generic.List<object>();

            foreach (var line in order.Lines.Where(l => l.QtyOrdered > l.QtyReserved))
            {
                var needed = line.QtyOrdered - line.QtyReserved;
                try
                {
                    var reservation = await _reservations.ReserveAsync(
                        order.WarehouseId, line.ProductId, order.Id,
                        line.Id, needed, user);
                    results.Add(new { lineId = line.Id, reserved = needed, reservationId = reservation.Id });
                }
                catch (Exception ex)
                {
                    results.Add(new { lineId = line.Id, reserved = 0m, error = ex.Message });
                }
            }

            return Ok(results);
        }

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var order = await _db.SalesOrders.Include(o => o.Reservations).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            if (order.Status == "Cancelled") return BadRequest("Already cancelled");

            var cancelUser = User.Identity?.Name ?? "system";
            // Release all active reservations
            foreach (var res in order.Reservations.Where(r => r.Status == "Active"))
                await _reservations.CancelReservationAsync(res.Id, cancelUser);

            order.Status = "Cancelled";
            await _db.SaveChangesAsync();
            return Ok(order);
        }
    }
}
