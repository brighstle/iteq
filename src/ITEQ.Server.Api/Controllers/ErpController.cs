using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using ITEQ.Server.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/erp")]
    [Authorize]
    public class ErpController : ControllerBase
    {
        private readonly ErpService _erp;
        private readonly ITEQDbContext _db;
        public ErpController(ErpService erp, ITEQDbContext db) { _erp = erp; _db = db; }

        /// <summary>
        /// Get Profit & Loss report
        /// </summary>
        [HttpGet("profit-loss")]
        [HttpGet("profitloss")]  // Alias for camelCase naming
        public async Task<ActionResult<object>> GetProfitLoss([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var result = await _erp.GetProfitLossAsync(dateFrom, dateTo);
            return Ok(result);
        }

        /// <summary>
        /// Get Balance Sheet report
        /// </summary>
        [HttpGet("balance-sheet")]
        [HttpGet("balancesheet")]  // Alias for camelCase naming
        public async Task<ActionResult<object>> GetBalanceSheet([FromQuery] DateTime? date)
        {
            var result = await _erp.GetBalanceSheetAsync(date);
            return Ok(result);
        }

        /// <summary>
        /// Get Trial Balance report
        /// </summary>
        [HttpGet("trial-balance")]
        [HttpGet("trialbalance")]  // Alias for camelCase naming
        public async Task<ActionResult<object>> GetTrialBalance([FromQuery] DateTime? date)
        {
            var result = await _erp.GetTrialBalanceAsync(date);
            return Ok(result);
        }

        /// <summary>
        /// Get AR/AP Aging report
        /// </summary>
        [HttpGet("ar-ap-aging")]
        public async Task<ActionResult<object>> GetArApAging([FromQuery] DateTime? date)
        {
            var result = await _erp.GetArApAgingAsync(date);
            return Ok(result);
        }

        /// <summary>
        /// Get Customer/Supplier Statement
        /// </summary>
        [HttpGet("statement")]
        public async Task<ActionResult<object>> GetStatement([FromQuery] Guid id, [FromQuery] string type, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var result = await _erp.GetStatementAsync(id, type, dateFrom, dateTo);
            return Ok(result);
        }

        /// <summary>
        /// Get POS Payments (Phase 1a: BankingView endpoint)
        /// Returns all POS payments with optional date range filtering
        /// </summary>
        [HttpGet("payments")]
        public async Task<ActionResult<List<PaymentDto>>> GetPayments(
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var query = _db.POSPayments.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(p => p.CreatedAt >= fromDate);

            if (toDate.HasValue)
                query = query.Where(p => p.CreatedAt <= toDate);

            var payments = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            // Join with sales to get SaleNo
            var sales = await _db.POSSales.AsNoTracking().ToListAsync();

            var result = payments.Select(p =>
            {
                var sale = sales.FirstOrDefault(s => s.Id == p.SaleId);
                return new PaymentDto
                {
                    Id = p.Id.ToString(),
                    SaleNo = sale?.SaleNo ?? "Unknown",
                    Amount = p.Amount,
                    Method = p.Method,
                    Reference = p.RefNo,
                    PaymentDate = p.CreatedAt,
                    RunningBalance = 0  // Will be computed client-side if needed
                };
            }).ToList();

            // Calculate running balance
            decimal balance = 0;
            foreach (var payment in result)
            {
                balance += payment.Amount;
                payment.RunningBalance = balance;
            }

            return Ok(result);
        }

    }

    public class PaymentDto
    {
        public string Id { get; set; } = string.Empty;
        public string SaleNo { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal RunningBalance { get; set; }
    }
}
