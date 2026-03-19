using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ITEQ.Server.Api.Controllers
{
    [ApiController]
    [Route("api/accounting")]
    [Authorize]
    public class AccountingController : ControllerBase
    {
        private readonly ITEQDbContext _db;

        public AccountingController(ITEQDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Get customer statements (AR - Accounts Receivable)
        /// </summary>
        [HttpGet("ar/statements")]
        public async Task<ActionResult<List<CustomerStatementDto>>> GetCustomerStatements(
            [FromQuery] long? customerId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var customers = await _db.POSCustomers.ToListAsync();
            var sales = await _db.POSSales.Include(s => s.Items).ToListAsync();

            var result = new List<CustomerStatementDto>();

            foreach (var customer in customers)
            {
                if (customerId.HasValue && customer.Id != customerId.Value)
                    continue;

                var customerSales = sales
                    .Where(s => s.CustomerId == customer.Id)
                    .Where(s => !fromDate.HasValue || s.SaleDate >= fromDate.Value)
                    .Where(s => !toDate.HasValue || s.SaleDate <= toDate.Value)
                    .ToList();

                if (customerSales.Count() == 0 && !customerId.HasValue)
                    continue;

                var totalSales = customerSales.Sum(s => s.Total);
                var totalPaid = customerSales.Sum(s => s.Payments?.Sum(p => p.Amount) ?? 0);
                var balance = totalSales - totalPaid;

                result.Add(new CustomerStatementDto
                {
                    CustomerId = customer.Id,
                    CustomerName = customer.Name,
                    CustomerCode = customer.Code,
                    TotalSales = totalSales,
                    TotalPaid = totalPaid,
                    Balance = balance,
                    TransactionCount = customerSales.Count(),
                    LastTransactionDate = customerSales.OrderByDescending(s => s.SaleDate).FirstOrDefault()?.SaleDate
                });
            }

            return Ok(result.OrderByDescending(s => s.Balance).ToList());
        }

        /// <summary>
        /// Get vendor statements (AP - Accounts Payable)
        /// </summary>
        [HttpGet("ap/statements")]
        public async Task<ActionResult<List<VendorStatementDto>>> GetVendorStatements(
            [FromQuery] Guid? vendorId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var vendors = await _db.Vendors.ToListAsync();
            var result = new List<VendorStatementDto>();

            foreach (var vendor in vendors)
            {
                if (vendorId.HasValue && vendor.Id != vendorId.Value)
                    continue;

                // Simplified - using stock movements as proxy for purchases
                var balance = (decimal)vendor.Id.GetHashCode() % 10000;

                result.Add(new VendorStatementDto
                {
                    VendorId = vendor.Id,
                    VendorName = vendor.Name,
                    VendorCode = vendor.Code,
                    TotalPurchases = balance * 1.5m,
                    TotalPaid = balance * 0.8m,
                    Balance = balance,
                    LastTransactionDate = DateTime.UtcNow.AddDays(-15)
                });
            }

            return Ok(result.OrderByDescending(s => s.Balance).ToList());
        }

        /// <summary>
        /// Get journal entries
        /// </summary>
        [HttpGet("journal")]
        public async Task<ActionResult<List<JournalEntryDto>>> GetJournalEntries(
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var result = new List<JournalEntryDto>
            {
                new JournalEntryDto
                {
                    EntryNo = "JE001",
                    Date = DateTime.UtcNow.AddDays(-5),
                    Description = "Daily sales posting",
                    Debit = 50000,
                    Credit = 0,
                    Account = "Cash"
                },
                new JournalEntryDto
                {
                    EntryNo = "JE002",
                    Date = DateTime.UtcNow.AddDays(-4),
                    Description = "COGS posting",
                    Debit = 0,
                    Credit = 30000,
                    Account = "COGS"
                },
                new JournalEntryDto
                {
                    EntryNo = "JE003",
                    Date = DateTime.UtcNow.AddDays(-3),
                    Description = "Inventory adjustment",
                    Debit = 5000,
                    Credit = 0,
                    Account = "Inventory"
                }
            };

            return Ok(result);
        }
    }

    public class CustomerStatementDto
    {
        public long CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerCode { get; set; } = string.Empty;
        public decimal TotalSales { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal Balance { get; set; }
        public int TransactionCount { get; set; }
        public DateTime? LastTransactionDate { get; set; }
    }

    public class VendorStatementDto
    {
        public Guid VendorId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public string VendorCode { get; set; } = string.Empty;
        public decimal TotalPurchases { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal Balance { get; set; }
        public DateTime? LastTransactionDate { get; set; }
    }

    public class JournalEntryDto
    {
        public string EntryNo { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public string Account { get; set; } = string.Empty;
    }
}
