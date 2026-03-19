using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/warehouses")]
    [Authorize]
    public class WarehousesController : ControllerBase
    {
        private readonly WmsDbContext _db;

        public WarehousesController(WmsDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetWarehouses()
        {
            var warehouses = await _db.Warehouses.AsNoTracking().ToListAsync();
            return Ok(warehouses);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetWarehouse(Guid id)
        {
            var warehouse = await _db.Warehouses.Include(w => w.Locations).FirstOrDefaultAsync(w => w.Id == id);
            if (warehouse == null) return NotFound();
            return Ok(warehouse);
        }

        [HttpPost]
        public async Task<IActionResult> CreateWarehouse([FromBody] Warehouse warehouse)
        {
            if (warehouse.Id == Guid.Empty) warehouse.Id = Guid.NewGuid();
            _db.Warehouses.Add(warehouse);
            await _db.SaveChangesAsync();
            return Ok(warehouse.Id);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateWarehouse(Guid id, [FromBody] Warehouse warehouse)
        {
            var existing = await _db.Warehouses.FindAsync(id);
            if (existing == null) return NotFound();
            existing.Name = warehouse.Name;
            await _db.SaveChangesAsync();
            return Ok(existing.Id);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWarehouse(Guid id)
        {
            var warehouse = await _db.Warehouses.FindAsync(id);
            if (warehouse == null) return NotFound();
            _db.Warehouses.Remove(warehouse);
            await _db.SaveChangesAsync();
            return Ok();
        }
    }
}
