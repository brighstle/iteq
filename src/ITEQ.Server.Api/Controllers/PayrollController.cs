using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Api.Controllers
{
    [ApiController]
    [Route("api/payroll")]
    [Authorize]
    public class PayrollController : ControllerBase
    {
        private readonly ITEQDbContext _db;

        public PayrollController(ITEQDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Get payroll run summary report
        /// </summary>
        [HttpGet("summary")]
        public async Task<ActionResult<List<object>>> GetPayrollSummary([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.PayrollRuns.AsQueryable();
                if (dateFrom.HasValue) query = query.Where(r => r.RunDate >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(r => r.RunDate <= dateTo.Value);

                var summary = await query
                    .Select(r => new
                    {
                        RunId = r.Id,
                        RunDate = r.RunDate
                    })
                    .OrderByDescending(r => r.RunDate)
                    .ToListAsync();

                return Ok(summary.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get payslip listing report
        /// </summary>
        [HttpGet("payslips")]
        public async Task<ActionResult<List<object>>> GetPayslips([FromQuery] Guid? employeeId, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.Payslips.AsQueryable();
                if (employeeId.HasValue) query = query.Where(p => p.EmployeeId == employeeId.Value);
                if (dateFrom.HasValue) query = query.Where(p => p.PayDate >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(p => p.PayDate <= dateTo.Value);

                var payslips = await query
                    .Select(p => new
                    {
                        PayslipId = p.Id,
                        EmployeeId = p.EmployeeId,
                        PayDate = p.PayDate
                    })
                    .OrderByDescending(p => p.PayDate)
                    .ToListAsync();

                return Ok(payslips.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get statutory deductions report (NSSF, NHIF, PAYE, etc.)
        /// </summary>
        [HttpGet("statutory")]
        public async Task<ActionResult<List<object>>> GetStatutoryDeductions([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.StatutoryDeductions.AsQueryable();
                if (dateFrom.HasValue) query = query.Where(d => d.Date >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(d => d.Date <= dateTo.Value);

                var deductions = await query
                    .Select(d => new
                    {
                        DeductionId = d.Id,
                        Date = d.Date
                    })
                    .OrderByDescending(d => d.Date)
                    .ToListAsync();

                return Ok(deductions.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get employee earnings/history report
        /// </summary>
        [HttpGet("earnings")]
        public async Task<ActionResult<List<object>>> GetEarningsHistory([FromQuery] Guid? employeeId, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.Payslips.AsQueryable();
                if (employeeId.HasValue) query = query.Where(p => p.EmployeeId == employeeId.Value);
                if (dateFrom.HasValue) query = query.Where(p => p.PayDate >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(p => p.PayDate <= dateTo.Value);

                var earnings = await query
                    .Select(p => new
                    {
                        EmployeeId = p.EmployeeId,
                        PayDate = p.PayDate
                    })
                    .OrderByDescending(p => p.PayDate)
                    .ToListAsync();

                return Ok(earnings.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
