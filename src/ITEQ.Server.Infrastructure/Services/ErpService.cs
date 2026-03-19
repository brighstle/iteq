using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class ErpService
    {
        private readonly ITEQDbContext _db;
        public ErpService(ITEQDbContext db) => _db = db;

        public async Task<Guid> AddCustomerAsync(Customer customer)
        {
            _db.Customers.Add(customer);
            await _db.SaveChangesAsync();
            return customer.Id;
        }

        public async Task<Guid> AddSalesOrderAsync(SalesOrder order)
        {
            _db.Add(order);
            await _db.SaveChangesAsync();
            return order.Id;
        }

        public async Task<Guid> AddInvoiceAsync(Invoice invoice)
        {
            _db.Add(invoice);
            await _db.SaveChangesAsync();
            return invoice.Id;
        }

        public async Task<Guid> AddPaymentAsync(Payment payment)
        {
            _db.Add(payment);
            await _db.SaveChangesAsync();
            return payment.Id;
        }

        public async Task<List<Customer>> GetCustomersAsync() => await _db.Customers.AsNoTracking().ToListAsync();
        public async Task<List<SalesOrder>> GetSalesOrdersAsync() => await _db.Set<SalesOrder>().Include(o => o.Items).ToListAsync();
        public async Task<List<Invoice>> GetInvoicesAsync() => await _db.Set<Invoice>().ToListAsync();
        public async Task<List<Payment>> GetPaymentsAsync() => await _db.Set<Payment>().ToListAsync();
        /// <summary>
        /// Get Profit & Loss report for a date range
        /// Revenue from completed POS sales + GL journal revenue entries
        /// COGS from StockLedger QtyOut
        /// Expenses from GL entries on accounts 6xxx
        /// </summary>
        public async Task<object> GetProfitLossAsync(DateTime? dateFrom, DateTime? dateTo)
        {
            var from = dateFrom ?? DateTime.UtcNow.AddMonths(-1);
            var to = dateTo ?? DateTime.UtcNow;

            // Revenue: Sum of completed POS sales
            var posSalesRevenue = await _db.POSSales
                .AsNoTracking()
                .Where(s => s.SaleDate >= from && s.SaleDate <= to && s.Status == "COMPLETED")
                .SumAsync(s => s.Total);

            // COGS: Sum of StockLedger QtyOut × estimated cost
            var cogs = await _db.StockLedgers
                .AsNoTracking()
                .Where(sl => sl.Date >= from && sl.Date <= to && sl.QtyOut > 0)
                .Join(_db.Products.AsNoTracking(), sl => sl.ProductId, p => p.Id, (sl, p) =>
                    new { sl.QtyOut, p.CostPrice })
                .SumAsync(x => x.QtyOut * x.CostPrice);

            // Expenses: Sum of GL entries on expense accounts (6xxx)
            var expenses = await _db.GLEntries
                .AsNoTracking()
                .Join(_db.ChartOfAccounts.AsNoTracking(), e => e.AccountId, a => a.Id, (e, a) =>
                    new { e.Debit, a.Code })
                .Where(x => x.Code.StartsWith("6") && x.Code.Length == 4)
                .SumAsync(x => x.Debit);

            var grossProfit = posSalesRevenue - cogs;
            var netProfit = grossProfit - expenses;

            return new
            {
                Period = new { From = from.Date, To = to.Date },
                Revenue = Math.Round(posSalesRevenue, 2),
                Cogs = Math.Round(cogs, 2),
                GrossProfit = Math.Round(grossProfit, 2),
                Expenses = Math.Round(expenses, 2),
                NetProfit = Math.Round(netProfit, 2),
                GrossProfitMargin = posSalesRevenue > 0 ? Math.Round((grossProfit / posSalesRevenue) * 100, 2) : 0
            };
        }

        /// <summary>
        /// Get Balance Sheet as of a specific date
        /// Shows asset, liability, and equity accounts with their balances
        /// </summary>
        public async Task<object> GetBalanceSheetAsync(DateTime? date)
        {
            var asOf = date ?? DateTime.UtcNow;

            var glEntries = await _db.GLEntries
                .AsNoTracking()
                .Join(_db.GLJournals.AsNoTracking(), e => e.JournalId, j => j.Id, (e, j) =>
                    new { Entry = e, Journal = j })
                .Where(x => x.Journal.Date <= asOf)
                .ToListAsync();

            var accounts = await _db.ChartOfAccounts.AsNoTracking().ToListAsync();

            var accountBalances = glEntries
                .GroupBy(x => x.Entry.AccountId)
                .Select(g => new
                {
                    AccountId = g.Key,
                    TotalDebit = g.Sum(x => x.Entry.Debit),
                    TotalCredit = g.Sum(x => x.Entry.Credit)
                })
                .ToList();

            var balanceSheet = accountBalances
                .Join(accounts, ab => ab.AccountId, a => a.Id, (ab, a) =>
                    new
                    {
                        a.Code,
                        a.Name,
                        a.Type,
                        Balance = ab.TotalDebit - ab.TotalCredit
                    })
                .GroupBy(x => x.Type)
                .Select(g => new
                {
                    Type = g.Key,
                    Accounts = g.Select(x => new { x.Code, x.Name, x.Balance }).ToList(),
                    Total = Math.Round(g.Sum(x => x.Balance), 2)
                })
                .ToList();

            return new
            {
                AsOf = asOf.Date,
                BalanceSheetData = balanceSheet
            };
        }

        /// <summary>
        /// Get Trial Balance as of a specific date
        /// Shows all GL accounts with their debit/credit balances
        /// </summary>
        public async Task<object> GetTrialBalanceAsync(DateTime? date)
        {
            var asOf = date ?? DateTime.UtcNow;

            var glEntries = await _db.GLEntries
                .AsNoTracking()
                .Join(_db.GLJournals.AsNoTracking(), e => e.JournalId, j => j.Id, (e, j) =>
                    new { Entry = e, Journal = j })
                .Where(x => x.Journal.Date <= asOf)
                .ToListAsync();

            var accounts = await _db.ChartOfAccounts.AsNoTracking().ToListAsync();

            var trialBalance = glEntries
                .GroupBy(x => x.Entry.AccountId)
                .Select(g => new
                {
                    AccountId = g.Key,
                    TotalDebit = g.Sum(x => x.Entry.Debit),
                    TotalCredit = g.Sum(x => x.Entry.Credit)
                })
                .Join(accounts, tb => tb.AccountId, a => a.Id, (tb, a) =>
                    new
                    {
                        a.Code,
                        a.Name,
                        Debit = tb.TotalDebit,
                        Credit = tb.TotalCredit,
                        Balance = tb.TotalDebit - tb.TotalCredit
                    })
                .OrderBy(x => x.Code)
                .ToList();

            var totalDebit = Math.Round(trialBalance.Sum(x => x.Debit), 2);
            var totalCredit = Math.Round(trialBalance.Sum(x => x.Credit), 2);

            return new
            {
                AsOf = asOf.Date,
                TrialBalanceData = trialBalance,
                Totals = new { TotalDebit = totalDebit, TotalCredit = totalCredit }
            };
        }

        /// <summary>
        /// Get AR/AP Aging report as of a specific date
        /// Buckets outstanding amounts by 0-30, 31-60, 61-90, 90+ days based on invoice/bill dates
        /// </summary>
        public async Task<object> GetArApAgingAsync(DateTime? date)
        {
            var asOf = date ?? DateTime.UtcNow;

            // AR Aging: From invoices with outstanding balances, bucketed by invoice date
            var invoices = await _db.Invoices
                .AsNoTracking()
                .Where(i => i.Balance > 0)
                .ToListAsync();
            var arAging = invoices
                .Select(i =>
                {
                    var daysOverdue = (asOf - i.InvoiceDate).Days;
                    var bucket = daysOverdue switch
                    {
                        <= 30 => "0-30 days",
                        <= 60 => "31-60 days",
                        <= 90 => "61-90 days",
                        _ => "90+ days"
                    };
                    return new { Invoice = i.Reference, Amount = i.Balance, Bucket = bucket };
                })
                .GroupBy(x => x.Bucket)
                .Select(g => new
                {
                    AgeBucket = g.Key,
                    Count = g.Count(),
                    TotalAmount = Math.Round(g.Sum(x => x.Amount), 2)
                })
                .OrderByDescending(x => x.TotalAmount)
                .ToList();

            // AP Aging: From customers with outstanding balances (simplified without purchase orders)
            // Bucket by customer balance only since we don't have bill dates
            var customers = await _db.Customers
                .AsNoTracking()
                .Where(c => c.Balance > 0)
                .ToListAsync();
            var apAging = new List<dynamic>
            {
                new { AgeBucket = "Current", Count = customers.Count, TotalAmount = Math.Round(customers.Sum(c => c.Balance), 2) }
            };

            return new
            {
                AsOf = asOf.Date,
                AccountsReceivable = arAging,
                AccountsPayable = apAging,
                TotalAr = Math.Round((decimal)arAging.Sum(x => x.TotalAmount), 2),
                TotalAp = Math.Round((decimal)apAging.Sum(x => x.TotalAmount), 2)
            };
        }

        /// <summary>
        /// Get customer or supplier statement for a date range
        /// Shows all transactions and running balance
        /// </summary>
        public async Task<object> GetStatementAsync(Guid id, string type, DateTime? dateFrom, DateTime? dateTo)
        {
            var from = dateFrom ?? DateTime.UtcNow.AddMonths(-1);
            var to = dateTo ?? DateTime.UtcNow;

            if (type.ToLower() == "customer")
            {
                var customer = await _db.Customers.FindAsync(id);
                if (customer == null)
                    return new { Error = "Customer not found" };

                var invoices = await _db.Invoices
                    .AsNoTracking()
                    .Where(i => i.CustomerId == id && i.InvoiceDate >= from && i.InvoiceDate <= to)
                    .OrderBy(i => i.InvoiceDate)
                    .ToListAsync();

                var payments = await _db.Payments
                    .AsNoTracking()
                    .Where(p => p.CustomerId == id && p.PaymentDate >= from && p.PaymentDate <= to)
                    .OrderBy(p => p.PaymentDate)
                    .ToListAsync();

                decimal balance = 0;
                var transactions = new List<dynamic>();
                foreach (var inv in invoices)
                {
                    balance += inv.Amount;
                    transactions.Add(new { Date = inv.InvoiceDate, Type = "Invoice", inv.Reference, Amount = inv.Amount, Balance = balance });
                }
                foreach (var pmt in payments)
                {
                    balance -= pmt.Amount;
                    transactions.Add(new { Date = pmt.PaymentDate, Type = "Payment", pmt.Reference, Amount = pmt.Amount, Balance = balance });
                }

                return new
                {
                    Type = "Customer",
                    customer.Code,
                    customer.Name,
                    Period = new { From = from.Date, To = to.Date },
                    OpeningBalance = customer.Balance - balance,
                    Transactions = transactions.OrderBy(x => x.Date).ToList(),
                    ClosingBalance = customer.Balance
                };
            }
            else if (type.ToLower() == "vendor")
            {
                var vendor = await _db.Vendors.FindAsync(id);
                if (vendor == null)
                    return new { Error = "Vendor not found" };

                // Placeholder for vendor transactions (would query purchase orders, bills, payments)
                return new
                {
                    Type = "Vendor",
                    vendor.Code,
                    vendor.Name,
                    Period = new { From = from.Date, To = to.Date },
                    Balance = vendor.Balance
                };
            }

            return new { Error = "Invalid statement type" };
        }
    }
}
