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
    [Route("api/wms/adjustments")]
    [Authorize]
    public class AdjustmentsController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly InventoryService _inventory;
        private readonly DocumentSequenceService _docSeq;

        public AdjustmentsController(WmsDbContext db, InventoryService inventory, DocumentSequenceService docSeq)
        {
            _db = db;
            _inventory = inventory;
            _docSeq = docSeq;
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] Guid? warehouseId, [FromQuery] string? status)
        {
            var q = _db.Adjustments.Include(a => a.Lines).AsQueryable();
            if (warehouseId.HasValue) q = q.Where(a => a.WarehouseId == warehouseId.Value);
            if (!string.IsNullOrEmpty(status)) q = q.Where(a => a.Status == status);
            return Ok(await q.OrderByDescending(a => a.CreatedAt).ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var adj = await _db.Adjustments.Include(a => a.Lines).FirstOrDefaultAsync(a => a.Id == id);
            return adj == null ? NotFound() : Ok(adj);
        }

        /// <summary>Create a manual stock adjustment (Draft status).</summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] WmsAdjustment body)
        {
            var adjNo = await _docSeq.NextAsync("ADJUSTMENT");
            var user = User.Identity?.Name ?? "system";

            var adj = new WmsAdjustment
            {
                Id = Guid.NewGuid(),
                AdjustmentNo = adjNo,
                WarehouseId = body.WarehouseId,
                Reason = body.Reason,
                Status = "Draft",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = user
            };

            foreach (var line in body.Lines)
            {
                adj.Lines.Add(new WmsAdjustmentLine
                {
                    Id = Guid.NewGuid(),
                    AdjustmentId = adj.Id,
                    ProductId = line.ProductId,
                    BinId = line.BinId,
                    LotNo = line.LotNo,
                    QtyAdjust = line.QtyAdjust,
                    UnitCost = line.UnitCost
                });
            }

            _db.Adjustments.Add(adj);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = adj.Id }, adj);
        }

        /// <summary>Post an adjustment — applies all lines to stock ledger.</summary>
        [HttpPost("{id}/post")]
        public async Task<IActionResult> Post(Guid id)
        {
            var adj = await _db.Adjustments.Include(a => a.Lines).FirstOrDefaultAsync(a => a.Id == id);
            if (adj == null) return NotFound();
            if (adj.Status != "Draft") return BadRequest("Adjustment is not in Draft status");

            var user = User.Identity?.Name ?? "system";

            foreach (var line in adj.Lines)
            {
                try
                {
                    await _inventory.AdjustStockAsync(
                        adj.WarehouseId, line.ProductId, line.BinId,
                        line.QtyAdjust, line.UnitCost,
                        $"ADJ:{adj.AdjustmentNo}", user, line.LotNo);
                }
                catch (Exception ex)
                {
                    return BadRequest(new { error = $"Line {line.Id}: {ex.Message}" });
                }
            }

            adj.Status = "Posted";
            adj.PostedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Ok(adj);
        }
    }
}
