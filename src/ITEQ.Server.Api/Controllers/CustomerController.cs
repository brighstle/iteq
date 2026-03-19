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
    [Route("api/customers")]
    [Authorize]
    public class CustomerController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        public CustomerController(ITEQDbContext db) => _db = db;

        [HttpGet]
        public async Task<List<POSCustomer>> GetAll([FromQuery] bool? isActive, [FromQuery] string? search)
        {
            var query = _db.POSCustomers.AsNoTracking().AsQueryable();

            if (isActive.HasValue)
                query = query.Where(c => c.IsActive == isActive.Value);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c =>
                    c.Name.Contains(search) ||
                    c.Code.Contains(search) ||
                    c.Phone.Contains(search));

            return await query.OrderBy(c => c.Name).ToListAsync();
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<POSCustomer>> Get(long id)
        {
            var customer = await _db.POSCustomers.FindAsync(id);
            return customer == null ? NotFound() : Ok(customer);
        }

        [HttpPost]
        public async Task<ActionResult<POSCustomer>> Create([FromBody] POSCustomer customer)
        {
            if (string.IsNullOrWhiteSpace(customer.Name))
                return BadRequest(new { error = "Name is required" });

            customer.CreatedAt = DateTime.UtcNow;
            _db.POSCustomers.Add(customer);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = customer.Id }, customer);
        }

        [HttpPut("{id:long}")]
        public async Task<ActionResult<POSCustomer>> Update(long id, [FromBody] POSCustomer updated)
        {
            var customer = await _db.POSCustomers.FindAsync(id);
            if (customer == null) return NotFound();

            customer.Name = updated.Name;
            customer.Code = updated.Code;
            customer.Phone = updated.Phone;
            customer.Email = updated.Email;
            customer.Location = updated.Location;
            customer.Balance = updated.Balance;
            customer.Credit = updated.Credit;
            customer.IsActive = updated.IsActive;

            await _db.SaveChangesAsync();
            return Ok(customer);
        }

        [HttpPatch("{id:long}/balance")]
        public async Task<IActionResult> UpdateBalance(long id, [FromBody] decimal newBalance)
        {
            var customer = await _db.POSCustomers.FindAsync(id);
            if (customer == null) return NotFound();

            customer.Balance = newBalance;
            await _db.SaveChangesAsync();
            return Ok(new { id, balance = customer.Balance });
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var customer = await _db.POSCustomers.FindAsync(id);
            if (customer == null) return NotFound();
            customer.IsActive = false;
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
