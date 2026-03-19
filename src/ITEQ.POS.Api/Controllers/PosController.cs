using System.Linq;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.POS.Infrastructure;
using ITEQ.POS.Infrastructure.Services;
using ITEQ.POS.Domain;

namespace ITEQ.POS.Api.Controllers
{
    [ApiController]
    [Route("api/pos")]
    [Authorize]
    public class PosController : ControllerBase
    {
        private readonly PosDbContext _db;
        private readonly PosSaleOrchestrator _orchestrator;
        public PosController(PosDbContext db, PosSaleOrchestrator orchestrator)
        {
            _db = db;
            _orchestrator = orchestrator;
        }

        [HttpPost("shifts/open")]
        public async Task<IActionResult> OpenShift([FromBody] OpenShiftRequest req)
        {
            var shift = new PosShift
            {
                Id = Guid.NewGuid(),
                TerminalId = req.TerminalId,
                CashierUser = req.CashierUser,
                OpenedAt = DateTime.UtcNow
            };
            _db.PosShifts.Add(shift);
            await _db.SaveChangesAsync();
            return Ok(shift);
        }

        [HttpPost("shifts/close")]
        public async Task<IActionResult> CloseShift([FromBody] CloseShiftRequest req)
        {
            var shift = await _db.PosShifts.FirstOrDefaultAsync(s => s.Id == req.ShiftId);
            if (shift == null) return NotFound();
            shift.ClosedAt = DateTime.UtcNow;
            shift.Totals = req.Totals;
            await _db.SaveChangesAsync();
            return Ok(shift);
        }

        [HttpPost("sales")]
        public async Task<IActionResult> CreateSale([FromBody] CreateSaleRequest req)
        {
            var sale = new PosSale
            {
                Id = Guid.NewGuid(),
                BranchId = req.BranchId,
                TerminalId = req.TerminalId,
                ShiftId = req.ShiftId,
                ReceiptNo = req.ReceiptNo,
                Status = "Posted",
                SoldAt = DateTime.UtcNow
            };
            var lines = req.Lines.Select(line => new PosSaleLine
            {
                Id = Guid.NewGuid(),
                SaleId = sale.Id,
                ProductId = line.ProductId,
                Qty = line.Qty,
                UnitPrice = line.UnitPrice,
                VatCode = line.VatCode,
                LineTotal = line.LineTotal
            }).ToList();
            var payments = req.Payments.Select(pay => new PosPayment
            {
                Id = Guid.NewGuid(),
                SaleId = sale.Id,
                Method = pay.Method,
                Amount = pay.Amount,
                Reference = pay.Reference
            }).ToList();
            var saleId = await _orchestrator.PostSaleAtomicAsync(sale, lines, payments);
            return Ok(sale);
        }

        [HttpGet("sales/{id}")]
        public async Task<IActionResult> GetSale(Guid id)
        {
            var sale = await _db.PosSales.Include(s => s.Lines).Include(s => s.Payments).FirstOrDefaultAsync(s => s.Id == id);
            if (sale == null) return NotFound();
            return Ok(sale);
        }

        [HttpGet("reports/z")]
        public async Task<IActionResult> GetZReport([FromQuery] Guid shiftId)
        {
            var sales = await _db.PosSales.Where(s => s.ShiftId == shiftId).ToListAsync();
            var payments = await _db.PosPayments.Where(p => sales.Select(s => s.Id).Contains(p.SaleId)).ToListAsync();
            return Ok(new { sales, payments });
        }

        [HttpGet("daily-summary")]
        public async Task<IActionResult> GetDailySummary()
        {
            var today = DateTime.UtcNow.Date;
            var sales = await _db.PosSales.Where(s => s.CreatedAt >= today).ToListAsync();
            var totalRevenue = sales.Sum(s => s.GrandTotal);
            return Ok(new { TotalRevenue = totalRevenue });
        }
    }

    public class OpenShiftRequest
    {
        public Guid TerminalId { get; set; }
        public string CashierUser { get; set; } = string.Empty;
    }
    public class CloseShiftRequest
    {
        public Guid ShiftId { get; set; }
        public decimal Totals { get; set; }
    }
    public class CreateSaleRequest
    {
        public Guid BranchId { get; set; }
        public Guid TerminalId { get; set; }
        public Guid ShiftId { get; set; }
        public string ReceiptNo { get; set; } = string.Empty;
        public List<CreateSaleLine> Lines { get; set; } = new();
        public List<CreateSalePayment> Payments { get; set; } = new();
    }
    public class CreateSaleLine
    {
        public Guid ProductId { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public string VatCode { get; set; } = string.Empty;
        public decimal LineTotal { get; set; }
    }
    public class CreateSalePayment
    {
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Reference { get; set; } = string.Empty;
    }
}
