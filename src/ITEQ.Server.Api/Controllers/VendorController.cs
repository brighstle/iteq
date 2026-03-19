using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/vendors")]
    [Authorize]
    public class VendorController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        public VendorController(ITEQDbContext db) => _db = db;

        [HttpGet]
        public async Task<List<Vendor>> GetAll() =>
            await _db.Vendors.AsNoTracking().OrderBy(v => v.Name).ToListAsync();

        [HttpGet("{id}")]
        public async Task<ActionResult<Vendor>> Get(Guid id)
        {
            var v = await _db.Vendors.FindAsync(id);
            return v == null ? NotFound() : Ok(v);
        }

        [HttpPost]
        public async Task<ActionResult<Vendor>> Create([FromBody] Vendor vendor)
        {
            if (string.IsNullOrWhiteSpace(vendor.Name))
                return BadRequest(new { error = "Name is required" });
            vendor.Id = Guid.NewGuid();
            _db.Vendors.Add(vendor);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = vendor.Id }, vendor);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<Vendor>> Update(Guid id, [FromBody] Vendor updated)
        {
            var vendor = await _db.Vendors.FindAsync(id);
            if (vendor == null) return NotFound();
            vendor.Name = updated.Name;
            vendor.Code = updated.Code;
            vendor.ContactPerson = updated.ContactPerson;
            vendor.Phone = updated.Phone;
            vendor.Email = updated.Email;
            vendor.Location = updated.Location;
            vendor.Balance = updated.Balance;
            vendor.IsActive = updated.IsActive;
            await _db.SaveChangesAsync();
            return Ok(vendor);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var vendor = await _db.Vendors.FindAsync(id);
            if (vendor == null) return NotFound();
            vendor.IsActive = false;
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
