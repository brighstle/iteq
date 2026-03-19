using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Api.Controllers
{
    /// <summary>
    /// CRUD management for the warehouse physical hierarchy:
    /// Warehouse → Zone → Aisle → Rack → Shelf → Bin
    /// </summary>
    [ApiController]
    [Route("api/wms/structure")]
    [Authorize]
    public class StructureController : ControllerBase
    {
        private readonly ITEQ.Wms.Infrastructure.WmsDbContext _db;

        public StructureController(ITEQ.Wms.Infrastructure.WmsDbContext db)
        {
            _db = db;
        }

        // ----------------------------------------------------------------
        // ZONES
        // ----------------------------------------------------------------
        [HttpGet("warehouses/{warehouseId}/zones")]
        public async Task<IActionResult> GetZones(Guid warehouseId) =>
            Ok(await _db.Zones.Where(z => z.WarehouseId == warehouseId).ToListAsync());

        [HttpPost("warehouses/{warehouseId}/zones")]
        public async Task<IActionResult> CreateZone(Guid warehouseId, [FromBody] Zone zone)
        {
            zone.Id = Guid.NewGuid();
            zone.WarehouseId = warehouseId;
            _db.Zones.Add(zone);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetZones), new { warehouseId }, zone);
        }

        [HttpPut("zones/{id}")]
        public async Task<IActionResult> UpdateZone(Guid id, [FromBody] Zone updated)
        {
            var zone = await _db.Zones.FindAsync(id);
            if (zone == null) return NotFound();
            zone.Code = updated.Code;
            zone.Name = updated.Name;
            zone.ZoneType = updated.ZoneType;
            await _db.SaveChangesAsync();
            return Ok(zone);
        }

        [HttpDelete("zones/{id}")]
        public async Task<IActionResult> DeleteZone(Guid id)
        {
            var zone = await _db.Zones.FindAsync(id);
            if (zone == null) return NotFound();
            _db.Zones.Remove(zone);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ----------------------------------------------------------------
        // AISLES
        // ----------------------------------------------------------------
        [HttpGet("zones/{zoneId}/aisles")]
        public async Task<IActionResult> GetAisles(Guid zoneId) =>
            Ok(await _db.Aisles.Where(a => a.ZoneId == zoneId).ToListAsync());

        [HttpPost("zones/{zoneId}/aisles")]
        public async Task<IActionResult> CreateAisle(Guid zoneId, [FromBody] Aisle aisle)
        {
            aisle.Id = Guid.NewGuid();
            aisle.ZoneId = zoneId;
            _db.Aisles.Add(aisle);
            await _db.SaveChangesAsync();
            return Created($"api/wms/structure/zones/{zoneId}/aisles", aisle);
        }

        [HttpPut("aisles/{id}")]
        public async Task<IActionResult> UpdateAisle(Guid id, [FromBody] Aisle updated)
        {
            var aisle = await _db.Aisles.FindAsync(id);
            if (aisle == null) return NotFound();
            aisle.Code = updated.Code;
            aisle.Name = updated.Name;
            await _db.SaveChangesAsync();
            return Ok(aisle);
        }

        [HttpDelete("aisles/{id}")]
        public async Task<IActionResult> DeleteAisle(Guid id)
        {
            var aisle = await _db.Aisles.FindAsync(id);
            if (aisle == null) return NotFound();
            _db.Aisles.Remove(aisle);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ----------------------------------------------------------------
        // RACKS
        // ----------------------------------------------------------------
        [HttpGet("aisles/{aisleId}/racks")]
        public async Task<IActionResult> GetRacks(Guid aisleId) =>
            Ok(await _db.Racks.Where(r => r.AisleId == aisleId).ToListAsync());

        [HttpPost("aisles/{aisleId}/racks")]
        public async Task<IActionResult> CreateRack(Guid aisleId, [FromBody] Rack rack)
        {
            rack.Id = Guid.NewGuid();
            rack.AisleId = aisleId;
            _db.Racks.Add(rack);
            await _db.SaveChangesAsync();
            return Created($"api/wms/structure/aisles/{aisleId}/racks", rack);
        }

        [HttpPut("racks/{id}")]
        public async Task<IActionResult> UpdateRack(Guid id, [FromBody] Rack updated)
        {
            var rack = await _db.Racks.FindAsync(id);
            if (rack == null) return NotFound();
            rack.Code = updated.Code;
            rack.Name = updated.Name;
            await _db.SaveChangesAsync();
            return Ok(rack);
        }

        [HttpDelete("racks/{id}")]
        public async Task<IActionResult> DeleteRack(Guid id)
        {
            var rack = await _db.Racks.FindAsync(id);
            if (rack == null) return NotFound();
            _db.Racks.Remove(rack);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ----------------------------------------------------------------
        // SHELVES
        // ----------------------------------------------------------------
        [HttpGet("racks/{rackId}/shelves")]
        public async Task<IActionResult> GetShelves(Guid rackId) =>
            Ok(await _db.Shelves.Where(s => s.RackId == rackId).ToListAsync());

        [HttpPost("racks/{rackId}/shelves")]
        public async Task<IActionResult> CreateShelf(Guid rackId, [FromBody] Shelf shelf)
        {
            shelf.Id = Guid.NewGuid();
            shelf.RackId = rackId;
            _db.Shelves.Add(shelf);
            await _db.SaveChangesAsync();
            return Created($"api/wms/structure/racks/{rackId}/shelves", shelf);
        }

        [HttpPut("shelves/{id}")]
        public async Task<IActionResult> UpdateShelf(Guid id, [FromBody] Shelf updated)
        {
            var shelf = await _db.Shelves.FindAsync(id);
            if (shelf == null) return NotFound();
            shelf.Code = updated.Code;
            shelf.Name = updated.Name;
            await _db.SaveChangesAsync();
            return Ok(shelf);
        }

        [HttpDelete("shelves/{id}")]
        public async Task<IActionResult> DeleteShelf(Guid id)
        {
            var shelf = await _db.Shelves.FindAsync(id);
            if (shelf == null) return NotFound();
            _db.Shelves.Remove(shelf);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ----------------------------------------------------------------
        // BINS
        // ----------------------------------------------------------------
        [HttpGet("warehouses/{warehouseId}/bins")]
        public async Task<IActionResult> GetBins(Guid warehouseId,
            [FromQuery] bool? pickOnly = null, [FromQuery] bool? bulkOnly = null)
        {
            var query = _db.Bins.Where(b => b.WarehouseId == warehouseId);
            if (pickOnly == true) query = query.Where(b => b.IsPickBin);
            if (bulkOnly == true) query = query.Where(b => b.IsBulkBin);
            return Ok(await query.OrderBy(b => b.SortOrder).ToListAsync());
        }

        [HttpGet("bins/{id}")]
        public async Task<IActionResult> GetBin(Guid id)
        {
            var bin = await _db.Bins.FindAsync(id);
            return bin == null ? NotFound() : Ok(bin);
        }

        [HttpPost("warehouses/{warehouseId}/bins")]
        public async Task<IActionResult> CreateBin(Guid warehouseId, [FromBody] Bin bin)
        {
            bin.Id = Guid.NewGuid();
            bin.WarehouseId = warehouseId;
            _db.Bins.Add(bin);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetBin), new { id = bin.Id }, bin);
        }

        [HttpPut("bins/{id}")]
        public async Task<IActionResult> UpdateBin(Guid id, [FromBody] Bin updated)
        {
            var bin = await _db.Bins.FindAsync(id);
            if (bin == null) return NotFound();
            bin.Code = updated.Code;
            bin.BinType = updated.BinType;
            bin.IsPickBin = updated.IsPickBin;
            bin.IsBulkBin = updated.IsBulkBin;
            bin.IsFrozen = updated.IsFrozen;
            bin.MinQty = updated.MinQty;
            bin.MaxQty = updated.MaxQty;
            bin.CapacityQty = updated.CapacityQty;
            bin.CapacityWeight = updated.CapacityWeight;
            bin.SortOrder = updated.SortOrder;
            bin.ZoneId = updated.ZoneId;
            bin.AisleId = updated.AisleId;
            bin.RackId = updated.RackId;
            bin.ShelfId = updated.ShelfId;
            await _db.SaveChangesAsync();
            return Ok(bin);
        }

        [HttpDelete("bins/{id}")]
        public async Task<IActionResult> DeleteBin(Guid id)
        {
            var bin = await _db.Bins.FindAsync(id);
            if (bin == null) return NotFound();
            _db.Bins.Remove(bin);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>
        /// Freeze or unfreeze a specific bin.
        /// </summary>
        [HttpPost("bins/{id}/freeze")]
        public async Task<IActionResult> FreezeBin(Guid id, [FromQuery] bool frozen = true)
        {
            var bin = await _db.Bins.FindAsync(id);
            if (bin == null) return NotFound();
            bin.IsFrozen = frozen;
            await _db.SaveChangesAsync();
            return Ok(new { id, isFrozen = bin.IsFrozen });
        }
    }
}
