using System;
using System.Collections.Generic;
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
    [Route("api/wms/stock-counts")]
    [Authorize]
    public class StockCountsController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly StockCountService _service;

        public StockCountsController(WmsDbContext db, StockCountService service)
        {
            _db = db;
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] Guid? warehouseId, [FromQuery] string? status)
        {
            var q = _db.StockCounts.AsQueryable();
            if (warehouseId.HasValue) q = q.Where(c => c.WarehouseId == warehouseId.Value);
            if (!string.IsNullOrEmpty(status)) q = q.Where(c => c.Status == status);
            return Ok(await q.OrderByDescending(c => c.CreatedAt).ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var count = await _db.StockCounts.Include(c => c.Lines).FirstOrDefaultAsync(c => c.Id == id);
            return count == null ? NotFound() : Ok(count);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCountRequest req)
        {
            var user = User.Identity?.Name ?? "system";
            try
            {
                var count = await _service.CreateStockCountAsync(
                    req.WarehouseId, req.CountType ?? "Cycle", user,
                    req.BinIds, req.Notes);
                return CreatedAtAction(nameof(Get), new { id = count.Id }, count);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id}/activate")]
        public async Task<IActionResult> Activate(Guid id)
        {
            try
            {
                await _service.ActivateAndFreezeAsync(id);
                return Ok(await _db.StockCounts.FindAsync(id));
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id}/count")]
        public async Task<IActionResult> RecordCounts(Guid id, [FromBody] List<CountLineEntry> entries)
        {
            var tuples = entries.Select(e => (e.LineId, e.ActualQty)).ToList();
            try
            {
                await _service.RecordCountAsync(id, tuples);
                return Ok(new { message = $"{entries.Count} count lines recorded" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id}/post")]
        public async Task<IActionResult> Post(Guid id)
        {
            var user = User.Identity?.Name ?? "system";
            try
            {
                await _service.PostVariancesAsync(id, user);
                return Ok(await _db.StockCounts.Include(c => c.Lines).FirstOrDefaultAsync(c => c.Id == id));
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        public class CreateCountRequest
        {
            public Guid WarehouseId { get; set; }
            public string? CountType { get; set; }
            public List<Guid>? BinIds { get; set; }
            public string? Notes { get; set; }
        }

        public class CountLineEntry
        {
            public Guid LineId { get; set; }
            public decimal ActualQty { get; set; }
        }
    }
}
