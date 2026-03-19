using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using ITEQ.Wms.Api.Reporting;
using System.IO;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/loading-sheets")]
    [Authorize]
    public class LoadingSheetsController : ControllerBase
    {
        private readonly ITEQ.Wms.Infrastructure.WmsDbContext _db;
        private readonly LoadingSheetService _service;
        private readonly LoadingSheetPrintDataLoader _printDataLoader;
        private readonly LoadingSheetPdfGenerator _pdfGenerator;

        public LoadingSheetsController(
            ITEQ.Wms.Infrastructure.WmsDbContext db,
            LoadingSheetService service,
            LoadingSheetPrintDataLoader printDataLoader,
            LoadingSheetPdfGenerator pdfGenerator)
        {
            _db = db;
            _service = service;
            _printDataLoader = printDataLoader;
            _pdfGenerator = pdfGenerator;
        }

        [HttpPost("create")]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateLoadingSheetRequest req)
        {
            var sheet = await _service.CreateLoadingSheetAsync(req.Route, req.Vehicle, req.Driver, req.WaveId, req.OrderIds, req.User);
            return Ok(sheet.Id);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<LoadingSheetDto>>> GetAll()
        {
            var sheets = await _db.LoadingSheets.AsNoTracking().ToListAsync();
            var dtos = sheets.Select(s => new LoadingSheetDto
            {
                Id = s.Id.ToString(),
                Reference = s.LoadingSheetNo,
                OrderRef = "",
                Status = s.Status,
                Driver = "",
                Vehicle = "",
                PlannedDate = DateTime.UtcNow,
                ActualDate = null,
                Notes = "",
                CreatedAt = s.CreatedAt
            }).ToList();
            return Ok(dtos);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<LoadingSheet>> Get(Guid id)
        {
            var sheet = await _db.LoadingSheets.Include(x => x.Orders).Include(x => x.Packages).FirstOrDefaultAsync(x => x.Id == id);
            if (sheet == null) return NotFound();
            return Ok(sheet);
        }

        [HttpPost("{id}/attach-packages")]
        public async Task<ActionResult> AttachPackages(Guid id, [FromBody] AttachPackagesRequest req)
        {
            await _service.AttachPackagesAsync(id, req.PackageIds);
            return Ok();
        }

        [HttpPost("{id}/scan-load")]
        public async Task<ActionResult> ScanLoad(Guid id, [FromBody] ScanLoadRequest req)
        {
            await _service.ScanLoadAsync(id, req.PackageNo, req.User);
            return Ok();
        }

        [HttpPost("{id}/dispatch")]
        public async Task<ActionResult> Dispatch(Guid id, [FromBody] DispatchRequest req)
        {
            await _service.DispatchAsync(id, req.WarehouseId, req.BranchId);
            return Ok();
        }

        [HttpPost("{id}/deliver")]
        public async Task<ActionResult> Deliver(Guid id)
        {
            await _service.DeliverAsync(id);
            return Ok();
        }

        [HttpGet("{id}/print/a4")]
        public async Task<IActionResult> PrintA4(Guid id)
        {
            var model = await _printDataLoader.GetPrintModelAsync(id);
            if (model == null)
                return NotFound();

            var pdfBytes = _pdfGenerator.Generate(model);
            return File(pdfBytes, "application/pdf", $"LoadingSheet_{model.LoadingSheetNo}.pdf");
        }
    }

    public class CreateLoadingSheetRequest
    {
        public string Route { get; set; } = string.Empty;
        public string Vehicle { get; set; } = string.Empty;
        public string Driver { get; set; } = string.Empty;
        public Guid? WaveId { get; set; }
        public List<Guid>? OrderIds { get; set; }
        public string User { get; set; } = string.Empty;
    }
    public class AttachPackagesRequest
    {
        public List<Guid> PackageIds { get; set; } = new();
    }
    public class ScanLoadRequest
    {
        public string PackageNo { get; set; } = string.Empty;
        public string User { get; set; } = string.Empty;
    }

    public class LoadingSheetDto
    {
        public string Id { get; set; } = "";
        public string Reference { get; set; } = "";
        public string OrderRef { get; set; } = "";
        public string Status { get; set; } = "";
        public string? Driver { get; set; }
        public string? Vehicle { get; set; }
        public DateTime PlannedDate { get; set; }
        public DateTime? ActualDate { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class DispatchRequest
    {
        public Guid WarehouseId { get; set; }
        public Guid BranchId { get; set; }
    }
}
