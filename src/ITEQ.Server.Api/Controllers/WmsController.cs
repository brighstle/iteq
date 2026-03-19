using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/wms")]
    public class WmsController : ControllerBase
    {
        private readonly WmsService _wms;
        private readonly ITEQDbContext _db;
        public WmsController(WmsService wms, ITEQDbContext db) { _wms = wms; _db = db; }

        [HttpGet("warehouses")]
        public async Task<ActionResult<List<WarehouseDto>>> GetWarehouses()
        {
            var warehouses = await _db.Warehouses.AsNoTracking().ToListAsync();
            var bins = await _db.Bins.AsNoTracking().ToListAsync();
            return Ok(warehouses.Select(w => new WarehouseDto
            {
                Id = w.Id.ToString(),
                Code = w.Code,
                Name = w.Name,
                BinCount = bins.Count(b => b.WarehouseId == w.Id),
                IsActive = w.IsActive
            }).ToList());
        }

        [HttpPost("warehouses")]
        public async Task<Guid> AddWarehouse([FromBody] CreateWarehouseRequest req)
        {
            var warehouse = new Warehouse
            {
                Id = Guid.NewGuid(),
                Code = req.Code,
                Name = req.Name,
                IsActive = req.IsActive
            };
            await _wms.AddWarehouseAsync(warehouse);
            return warehouse.Id;
        }

        [HttpPut("warehouses/{id}")]
        public async Task<IActionResult> UpdateWarehouse(Guid id, [FromBody] CreateWarehouseRequest req)
        {
            var existing = await _db.Warehouses.FindAsync(id);
            if (existing == null) return NotFound();
            existing.Code = req.Code;
            existing.Name = req.Name;
            existing.IsActive = req.IsActive;
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpDelete("warehouses/{id}")]
        public async Task<IActionResult> DeleteWarehouse(Guid id)
        {
            var existing = await _db.Warehouses.FindAsync(id);
            if (existing == null) return NotFound();
            _db.Warehouses.Remove(existing);
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("bins/{warehouseId}")]
        public async Task<List<Bin>> GetBins(Guid warehouseId) => await _wms.GetBinsAsync(warehouseId);

        [HttpPost("bins")]
        public async Task<Guid> AddBin(Bin bin) => await _wms.AddBinAsync(bin);

        [HttpPost("transfer")]
        public async Task<Guid> TransferStock([FromBody] TransferRequest req) => await _wms.TransferStockAsync(req.Transfer, req.BranchId);

        // Loading Sheets CRUD (Phase 1b: Deliveries/Dispatch endpoints)
        [HttpGet("loading-sheets")]
        public async Task<ActionResult<List<LoadingSheetDto>>> GetLoadingSheets(
            [FromQuery] string? status = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var query = _db.LoadingSheets.AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(ls => ls.Status == status);

            if (fromDate.HasValue)
                query = query.Where(ls => ls.CreatedAt >= fromDate);

            if (toDate.HasValue)
                query = query.Where(ls => ls.CreatedAt <= toDate);

            var sheets = await query.OrderByDescending(ls => ls.CreatedAt).ToListAsync();

            return Ok(sheets.Select(ls => new LoadingSheetDto
            {
                Id = ls.Id.ToString(),
                Reference = ls.Reference,
                OrderRef = ls.OrderRef,
                Status = ls.Status,
                Driver = ls.Driver,
                Vehicle = ls.Vehicle,
                PlannedDate = ls.PlannedDate,
                ActualDate = ls.ActualDate,
                Notes = ls.Notes,
                CreatedAt = ls.CreatedAt
            }).ToList());
        }

        [HttpGet("loading-sheets/{id}")]
        public async Task<ActionResult<LoadingSheetDto>> GetLoadingSheet(Guid id)
        {
            var sheet = await _db.LoadingSheets.FindAsync(id);
            if (sheet == null)
                return NotFound(new { error = "Loading sheet not found" });

            return Ok(new LoadingSheetDto
            {
                Id = sheet.Id.ToString(),
                Reference = sheet.Reference,
                OrderRef = sheet.OrderRef,
                Status = sheet.Status,
                Driver = sheet.Driver,
                Vehicle = sheet.Vehicle,
                PlannedDate = sheet.PlannedDate,
                ActualDate = sheet.ActualDate,
                Notes = sheet.Notes,
                CreatedAt = sheet.CreatedAt
            });
        }

        [HttpPost("loading-sheets")]
        public async Task<ActionResult<LoadingSheetDto>> CreateLoadingSheet([FromBody] CreateLoadingSheetRequest req)
        {
            var sheet = new LoadingSheet
            {
                Id = Guid.NewGuid(),
                Reference = $"LS-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
                OrderRef = req.OrderRef,
                Status = req.Status ?? "PENDING",
                Driver = req.Driver,
                Vehicle = req.Vehicle,
                PlannedDate = req.PlannedDate ?? DateTime.UtcNow.AddDays(1),
                Notes = req.Notes,
                BranchId = Guid.Empty,
                CreatedAt = DateTime.UtcNow
            };

            _db.LoadingSheets.Add(sheet);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetLoadingSheet), new { id = sheet.Id }, new LoadingSheetDto
            {
                Id = sheet.Id.ToString(),
                Reference = sheet.Reference,
                OrderRef = sheet.OrderRef,
                Status = sheet.Status,
                Driver = sheet.Driver,
                Vehicle = sheet.Vehicle,
                PlannedDate = sheet.PlannedDate,
                ActualDate = sheet.ActualDate,
                Notes = sheet.Notes,
                CreatedAt = sheet.CreatedAt
            });
        }

        [HttpPut("loading-sheets/{id}")]
        public async Task<ActionResult<LoadingSheetDto>> UpdateLoadingSheet(Guid id, [FromBody] UpdateLoadingSheetRequest req)
        {
            var sheet = await _db.LoadingSheets.FindAsync(id);
            if (sheet == null)
                return NotFound(new { error = "Loading sheet not found" });

            if (!string.IsNullOrEmpty(req.Status))
                sheet.Status = req.Status;

            if (!string.IsNullOrEmpty(req.Driver))
                sheet.Driver = req.Driver;

            if (!string.IsNullOrEmpty(req.Vehicle))
                sheet.Vehicle = req.Vehicle;

            if (req.PlannedDate.HasValue)
                sheet.PlannedDate = req.PlannedDate.Value;

            if (req.ActualDate.HasValue)
                sheet.ActualDate = req.ActualDate.Value;

            if (!string.IsNullOrEmpty(req.Notes))
                sheet.Notes = req.Notes;

            _db.LoadingSheets.Update(sheet);
            await _db.SaveChangesAsync();

            return Ok(new LoadingSheetDto
            {
                Id = sheet.Id.ToString(),
                Reference = sheet.Reference,
                OrderRef = sheet.OrderRef,
                Status = sheet.Status,
                Driver = sheet.Driver,
                Vehicle = sheet.Vehicle,
                PlannedDate = sheet.PlannedDate,
                ActualDate = sheet.ActualDate,
                Notes = sheet.Notes,
                CreatedAt = sheet.CreatedAt
            });
        }
    }

    public class WarehouseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int BinCount { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateWarehouseRequest
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class TransferRequest
    {
        public StockTransfer Transfer { get; set; }
        public Guid BranchId { get; set; }
    }

    public class LoadingSheetDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string OrderRef { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Driver { get; set; }
        public string? Vehicle { get; set; }
        public DateTime PlannedDate { get; set; }
        public DateTime? ActualDate { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateLoadingSheetRequest
    {
        public string OrderRef { get; set; } = string.Empty;
        public string? Status { get; set; }
        public string? Driver { get; set; }
        public string? Vehicle { get; set; }
        public DateTime? PlannedDate { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateLoadingSheetRequest
    {
        public string? Status { get; set; }
        public string? Driver { get; set; }
        public string? Vehicle { get; set; }
        public DateTime? PlannedDate { get; set; }
        public DateTime? ActualDate { get; set; }
        public string? Notes { get; set; }
    }
}

