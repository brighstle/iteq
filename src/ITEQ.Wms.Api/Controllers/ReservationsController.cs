using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/reservations")]
    [Authorize]
    public class ReservationsController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly ReservationService _reservations;

        public ReservationsController(WmsDbContext db, ReservationService reservations)
        {
            _db = db;
            _reservations = reservations;
        }

        [HttpGet]
        public async Task<IActionResult> List(
            [FromQuery] Guid? productId, [FromQuery] Guid? warehouseId,
            [FromQuery] Guid? salesOrderId, [FromQuery] string? status)
        {
            var q = _db.Reservations.AsQueryable();
            if (productId.HasValue) q = q.Where(r => r.ProductId == productId.Value);
            if (warehouseId.HasValue) q = q.Where(r => r.WarehouseId == warehouseId.Value);
            if (salesOrderId.HasValue) q = q.Where(r => r.SalesOrderId == salesOrderId.Value);
            if (!string.IsNullOrEmpty(status)) q = q.Where(r => r.Status == status);
            return Ok(await q.ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var res = await _db.Reservations.FindAsync(id);
            return res == null ? NotFound() : Ok(res);
        }

        [HttpPost]
        public async Task<IActionResult> Reserve([FromBody] ReserveRequest req)
        {
            var user = User.Identity?.Name ?? "system";
            try
            {
                var res = await _reservations.ReserveAsync(
                    req.WarehouseId, req.ProductId, req.SalesOrderId,
                    req.SalesOrderLineId, req.Qty, user,
                    req.PreferredBinId, req.LotNo);
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            try
            {
                var cancelUser = User.Identity?.Name ?? "system";
                await _reservations.CancelReservationAsync(id, cancelUser);
                return Ok(new { message = "Reservation cancelled" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id}/fulfill")]
        public async Task<IActionResult> Fulfill(Guid id)
        {
            try
            {
                await _reservations.FulfillReservationAsync(id);
                return Ok(new { message = "Reservation fulfilled" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>Returns available quantity (on-hand minus reserved) across all bins.</summary>
        [HttpGet("available")]
        public async Task<IActionResult> GetAvailable([FromQuery] Guid productId, [FromQuery] Guid warehouseId)
        {
            var available = await _reservations.GetAvailableAsync(warehouseId, productId);
            return Ok(new { productId, warehouseId, qtyAvailable = available });
        }

        public class ReserveRequest
        {
            public Guid ProductId { get; set; }
            public Guid WarehouseId { get; set; }
            public decimal Qty { get; set; }
            public Guid SalesOrderId { get; set; }
            public Guid? SalesOrderLineId { get; set; }
            public Guid? PreferredBinId { get; set; }
            public string? LotNo { get; set; }
        }
    }
}
