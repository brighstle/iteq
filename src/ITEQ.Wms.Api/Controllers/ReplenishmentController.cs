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
    [Route("api/wms/replenishment")]
    [Authorize]
    public class ReplenishmentController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly ReplenishmentService _service;

        public ReplenishmentController(WmsDbContext db, ReplenishmentService service)
        {
            _db = db;
            _service = service;
        }

        [HttpGet("tasks")]
        public async Task<IActionResult> ListTasks([FromQuery] Guid? warehouseId, [FromQuery] string? status)
        {
            var q = _db.ReplenishmentTasks.AsQueryable();
            if (warehouseId.HasValue) q = q.Where(t => t.WarehouseId == warehouseId.Value);
            if (!string.IsNullOrEmpty(status)) q = q.Where(t => t.Status == status);
            return Ok(await q.OrderByDescending(t => t.CreatedAt).ToListAsync());
        }

        [HttpGet("tasks/{id}")]
        public async Task<IActionResult> GetTask(Guid id)
        {
            var task = await _db.ReplenishmentTasks.FindAsync(id);
            return task == null ? NotFound() : Ok(task);
        }

        /// <summary>Detect low pick bins and return candidates (does NOT create tasks).</summary>
        [HttpGet("detect")]
        public async Task<IActionResult> Detect([FromQuery] Guid warehouseId)
        {
            var candidates = await _service.DetectLowPickBinsAsync(warehouseId);
            return Ok(candidates);
        }

        /// <summary>Create a single replenishment task manually.</summary>
        [HttpPost("tasks")]
        public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest req)
        {
            var user = User.Identity?.Name ?? "system";
            try
            {
                var task = await _service.CreateTaskAsync(
                    req.WarehouseId, req.ProductId,
                    req.FromBinId, req.ToBinId, req.Qty, user);
                return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>Auto-generate replenishment tasks for all low-stock pick bins.</summary>
        [HttpPost("auto")]
        public async Task<IActionResult> AutoReplenish([FromQuery] Guid warehouseId)
        {
            var user = User.Identity?.Name ?? "system";
            var created = await _service.AutoReplenishAsync(warehouseId, user);
            return Ok(new { tasksCreated = created });
        }

        /// <summary>Confirm a replenishment task — stock is physically moved.</summary>
        [HttpPost("tasks/{id}/confirm")]
        public async Task<IActionResult> ConfirmTask(Guid id, [FromBody] ConfirmTaskRequest req)
        {
            var user = User.Identity?.Name ?? "system";
            try
            {
                await _service.ConfirmReplenishmentAsync(id, req.QtyMoved, user);
                return Ok(await _db.ReplenishmentTasks.FindAsync(id));
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>Cancel a pending replenishment task.</summary>
        [HttpPost("tasks/{id}/cancel")]
        public async Task<IActionResult> CancelTask(Guid id)
        {
            var user = User.Identity?.Name ?? "system";
            try
            {
                await _service.CancelTaskAsync(id, user);
                return Ok(new { message = "Task cancelled" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        public class CreateTaskRequest
        {
            public Guid WarehouseId { get; set; }
            public Guid ProductId { get; set; }
            public Guid FromBinId { get; set; }
            public Guid ToBinId { get; set; }
            public decimal Qty { get; set; }
        }

        public class ConfirmTaskRequest
        {
            public decimal QtyMoved { get; set; }
        }
    }
}
