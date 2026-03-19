using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/waves")]
    [Authorize]
    public class WavesController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly WavePlannerService _planner;
        private readonly WavePickingService _picking;
        public WavesController(WmsDbContext db, WavePlannerService planner, WavePickingService picking)
        {
            _db = db;
            _planner = planner;
            _picking = picking;
        }

        [HttpPost("create")]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateWaveRequest req)
        {
            var wave = await _planner.CreateWaveFromOrdersAsync(req.CriteriaJson, req.OrderIds, req.User);
            return Ok(wave.Id);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Wave>> Get(Guid id)
        {
            var wave = await _db.Waves.Include(w => w.Orders).Include(w => w.Lines).FirstOrDefaultAsync(w => w.Id == id);
            if (wave == null) return NotFound();
            return Ok(wave);
        }

        [HttpPost("{id}/release")]
        public async Task<ActionResult> Release(Guid id, [FromBody] ReleaseWaveRequest req)
        {
            await _picking.ReleaseWaveAsync(id, req.User);
            return Ok();
        }

        [HttpGet("{id}/picklist")]
        public async Task<ActionResult<List<WaveLine>>> PickList(Guid id)
        {
            var lines = await _db.WaveLines.Where(l => l.WaveId == id).ToListAsync();
            return Ok(lines);
        }

        [HttpPost("{id}/pick/confirm")]
        public async Task<ActionResult> ConfirmPick(Guid id, [FromBody] ConfirmPickRequest req)
        {
            await _picking.ConfirmPickAsync(id, req.Picks, req.WarehouseId, req.BranchId);
            return Ok();
        }

        [HttpPost("{id}/close-picking")]
        public async Task<ActionResult> ClosePicking(Guid id)
        {
            var wave = await _db.Waves.FindAsync(id);
            if (wave == null) return NotFound();
            wave.Status = "Picked";
            await _db.SaveChangesAsync();
            return Ok();
        }
    }

    public class CreateWaveRequest
    {
        public string CriteriaJson { get; set; } = string.Empty;
        public List<Guid> OrderIds { get; set; } = new();
        public string User { get; set; } = string.Empty;
    }
    public class ReleaseWaveRequest
    {
        public string User { get; set; } = string.Empty;
    }

    public class ConfirmPickRequest
    {
        public List<WavePick> Picks { get; set; } = new();
        public Guid WarehouseId { get; set; }
        public Guid BranchId { get; set; }
    }
}
