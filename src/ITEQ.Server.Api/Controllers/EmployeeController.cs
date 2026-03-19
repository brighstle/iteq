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
    [Route("api/employees")]
    [Authorize]
    public class EmployeeController : ControllerBase
    {
        private readonly ITEQDbContext _db;

        /// <summary>
        /// Get payroll run summary
        /// </summary>
        [HttpGet("payroll-summary")]
        public async Task<ActionResult<List<object>>> GetPayrollSummary([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            // Placeholder: Replace with real payroll logic
            var summary = await _db.PayrollRuns.Where(r => (!dateFrom.HasValue || r.RunDate >= dateFrom) && (!dateTo.HasValue || r.RunDate <= dateTo)).ToListAsync();
            return Ok(summary);
        }

        /// <summary>
        /// Get payslip listing
        /// </summary>
        [HttpGet("payslips")]
        public async Task<ActionResult<List<object>>> GetPayslips([FromQuery] Guid? employeeId, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            // Placeholder: Replace with real payslip logic
            var payslips = await _db.Payslips.Where(p => (!employeeId.HasValue || p.EmployeeId == employeeId) && (!dateFrom.HasValue || p.PayDate >= dateFrom) && (!dateTo.HasValue || p.PayDate <= dateTo)).ToListAsync();
            return Ok(payslips);
        }

        /// <summary>
        /// Get statutory deductions (NSSF, NHIF, PAYE, etc.)
        /// </summary>
        [HttpGet("statutory-deductions")]
        public async Task<ActionResult<List<object>>> GetStatutoryDeductions([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            // Placeholder: Replace with real deduction logic
            var deductions = await _db.StatutoryDeductions.Where(d => (!dateFrom.HasValue || d.Date >= dateFrom) && (!dateTo.HasValue || d.Date <= dateTo)).ToListAsync();
            return Ok(deductions);
        }

        /// <summary>
        /// Get employee earnings/history
        /// </summary>
        [HttpGet("earnings-history")]
        public async Task<ActionResult<List<object>>> GetEarningsHistory([FromQuery] Guid employeeId)
        {
            // Placeholder: Replace with real earnings logic
            var earnings = await _db.Payslips.Where(p => p.EmployeeId == employeeId).ToListAsync();
            return Ok(earnings);
        }

        // ...existing code...
        public EmployeeController(ITEQDbContext db) => _db = db;

        [HttpGet]
        public async Task<List<Employee>> GetAll() =>
            await _db.Employees.AsNoTracking().OrderBy(e => e.FullName).ToListAsync();

        [HttpGet("{id}")]
        public async Task<ActionResult<Employee>> Get(Guid id)
        {
            var e = await _db.Employees.FindAsync(id);
            return e == null ? NotFound() : Ok(e);
        }

        [HttpPost]
        public async Task<ActionResult<Employee>> Create([FromBody] Employee employee)
        {
            if (string.IsNullOrWhiteSpace(employee.FullName))
                return BadRequest(new { error = "Full name is required" });
            employee.Id = Guid.NewGuid();
            if (string.IsNullOrWhiteSpace(employee.EmployeeNo))
                employee.EmployeeNo = $"EMP{DateTime.UtcNow:yyyyMMddHHmmss}";
            _db.Employees.Add(employee);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = employee.Id }, employee);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<Employee>> Update(Guid id, [FromBody] Employee updated)
        {
            var emp = await _db.Employees.FindAsync(id);
            if (emp == null) return NotFound();
            emp.FullName = updated.FullName;
            emp.EmployeeNo = updated.EmployeeNo;
            emp.Position = updated.Position;
            emp.Department = updated.Department;
            emp.Phone = updated.Phone;
            emp.Email = updated.Email;
            emp.HireDate = updated.HireDate;
            emp.Salary = updated.Salary;
            emp.IsActive = updated.IsActive;
            await _db.SaveChangesAsync();
            return Ok(emp);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var emp = await _db.Employees.FindAsync(id);
            if (emp == null) return NotFound();
            emp.IsActive = false;
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
