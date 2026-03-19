using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using ITEQ.Accounting.Domain.Entities;
using ITEQ.Accounting.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Accounting.Api.Controllers
{
    [ApiController]
    [Route("api/accounting")]
    public class AccountingController : ControllerBase
    {
        // Allowed event codes
        private static readonly HashSet<string> AllowedEventCodes = new HashSet<string>
        {
            "WMS_GOODS_RECEIPT",
            "WMS_DISPATCH",
            "WMS_STOCK_ADJUSTMENT_INCREASE",
            "WMS_STOCK_ADJUSTMENT_DECREASE"
        };

        private readonly AccountingDbContext _db;
        public AccountingController(AccountingDbContext db) => _db = db;

        [HttpGet("posting-profiles")]
        public IActionResult GetPostingProfiles([FromQuery] Guid branchId)
        {
            var profiles = _db.PostingProfiles.Where(p => p.BranchId == branchId).ToList();
            return Ok(profiles);
        }

        [HttpGet("posting-profiles/{id}")]
        public IActionResult GetPostingProfile(Guid id)
        {
            var profile = _db.PostingProfiles.Find(id);
            if (profile == null) return NotFound();
            var lines = _db.PostingProfileLines.Where(l => l.ProfileId == id).ToList();
            return Ok(new { profile, lines });
        }

        [HttpPut("posting-profiles/{id}/lines")]
        public async Task<IActionResult> UpdatePostingProfileLines(Guid id, [FromBody] List<PostingProfileLine> lines)
        {
            var profile = _db.PostingProfiles.Find(id);
            if (profile == null) return NotFound();
            // Validate event codes and prevent duplicates
            var eventCodes = new HashSet<string>();
            foreach (var line in lines)
            {
                if (!AllowedEventCodes.Contains(line.EventCode))
                    return BadRequest($"Invalid event code: {line.EventCode}");
                if (!eventCodes.Add(line.EventCode))
                    return BadRequest($"Duplicate event code: {line.EventCode}");
                // Validate accounts
                var debit = _db.ChartOfAccounts.FirstOrDefault(a => a.Id == line.DebitAccountId && a.IsActive);
                var credit = _db.ChartOfAccounts.FirstOrDefault(a => a.Id == line.CreditAccountId && a.IsActive);
                if (debit == null || credit == null)
                    return BadRequest($"Invalid or inactive account id: {line.DebitAccountId} or {line.CreditAccountId}");
            }
            // Remove old lines
            var oldLines = _db.PostingProfileLines.Where(l => l.ProfileId == id);
            _db.PostingProfileLines.RemoveRange(oldLines);
            _db.PostingProfileLines.AddRange(lines);
            await _db.SaveChangesAsync();
            return Ok();
        }


        [HttpGet("health")]
        public IActionResult Health() => Ok(new { status = "ok" });

        [HttpPost("coa")]
        public async Task<IActionResult> CreateAccount([FromBody] ChartOfAccount account)
        {
            _db.ChartOfAccounts.Add(account);
            await _db.SaveChangesAsync();
            return Ok(account.Id);
        }

        [HttpGet("coa")]
        public async Task<IActionResult> GetAccounts([FromQuery] Guid branchId)
        {
            var accounts = await Task.Run(() => _db.ChartOfAccounts.Where(a => a.BranchId == branchId).ToList());
            return Ok(accounts);
        }

        [HttpPost("journals")]
        public async Task<IActionResult> PostJournal([FromBody] GLJournal journal)
        {
            _db.GLJournals.Add(journal);
            await _db.SaveChangesAsync();
            return Ok(journal.Id);
        }

        [HttpPost("journals/{id}/reverse")]
        public async Task<IActionResult> ReverseJournal(Guid id)
        {
            var original = _db.GLJournals.Find(id);
            if (original == null) return NotFound();
            var reversal = new GLJournal
            {
                Id = Guid.NewGuid(),
                BranchId = original.BranchId,
                DocType = original.DocType,
                DocId = original.DocId,
                DocNo = original.DocNo,
                Memo = "Reversal of " + original.Id,
                PostedAt = DateTime.UtcNow,
                PostedBy = original.PostedBy,
                ReversalOfId = original.Id
            };
            _db.GLJournals.Add(reversal);
            await _db.SaveChangesAsync();
            return Ok(reversal.Id);
        }

        [HttpGet("reports/trial-balance")]
        public IActionResult TrialBalance([FromQuery] Guid branchId, [FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            var entries = _db.GLEntries.Where(e => e.BranchId == branchId && e.EntryDate >= from && e.EntryDate <= to);
            var grouped = entries.GroupBy(e => e.AccountId).Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) }).ToList();
            return Ok(grouped);
        }

        [HttpGet("reports/general-ledger")]
        public IActionResult GeneralLedger([FromQuery] Guid branchId, [FromQuery] Guid accountId, [FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            var entries = _db.GLEntries.Where(e => e.BranchId == branchId && e.AccountId == accountId && e.EntryDate >= from && e.EntryDate <= to).ToList();
            return Ok(entries);
        }

        [HttpPost("periods/close")]
        public async Task<IActionResult> ClosePeriod([FromBody] FiscalPeriod period)
        {
            var fp = _db.FiscalPeriods.FirstOrDefault(p => p.BranchId == period.BranchId && p.Year == period.Year && p.Month == period.Month);
            if (fp == null) return NotFound();
            fp.Status = "CLOSED";
            fp.ClosedAt = DateTime.UtcNow;
            fp.ClosedBy = period.ClosedBy;
            await _db.SaveChangesAsync();
            return Ok(fp.Id);
        }
            // AR: Customers
            [HttpGet("ar/customers")]
            public IActionResult GetCustomers([FromQuery] Guid branchId)
            {
                var customers = _db.Customers.Where(c => c.BranchId == branchId).ToList();
                return Ok(customers);
            }

            [HttpPost("ar/customers")]
            public async Task<IActionResult> AddCustomer([FromBody] Customer customer)
            {
                _db.Customers.Add(customer);
                await _db.SaveChangesAsync();
                return Ok(customer.Id);
            }

            [HttpPut("ar/customers/{id}")]
            public async Task<IActionResult> EditCustomer(Guid id, [FromBody] Customer customer)
            {
                var existing = _db.Customers.Find(id);
                if (existing == null) return NotFound();
                existing.Name = customer.Name;
                existing.Email = customer.Email;
                existing.Phone = customer.Phone;
                existing.Address = customer.Address;
                existing.Status = customer.Status;
                existing.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                return Ok(existing.Id);
            }

            // AR: Invoices
            [HttpGet("ar/invoices")]
            public IActionResult GetARInvoices([FromQuery] Guid branchId)
            {
                var invoices = _db.ARInvoices.Where(i => i.BranchId == branchId).ToList();
                return Ok(invoices);
            }

            [HttpPost("ar/invoices")]
            public async Task<IActionResult> CreateARInvoice([FromBody] ARInvoice invoice)
            {
                _db.ARInvoices.Add(invoice);
                await _db.SaveChangesAsync();
                return Ok(invoice.Id);
            }

            [HttpPut("ar/invoices/{id}")]
            public async Task<IActionResult> UpdateARInvoice(Guid id, [FromBody] ARInvoice invoice)
            {
                var existing = _db.ARInvoices.Find(id);
                if (existing == null) return NotFound();
                existing.Status = invoice.Status;
                existing.Currency = invoice.Currency;
                existing.Subtotal = invoice.Subtotal;
                existing.TaxTotal = invoice.TaxTotal;
                existing.Total = invoice.Total;
                existing.PostedAt = invoice.PostedAt;
                existing.PostedBy = invoice.PostedBy;
                existing.VoidedAt = invoice.VoidedAt;
                existing.VoidedBy = invoice.VoidedBy;
                existing.VoidReason = invoice.VoidReason;
                await _db.SaveChangesAsync();
                return Ok(existing.Id);
            }

            [HttpPost("ar/invoices/{id}/post")]
            public async Task<IActionResult> PostARInvoice(Guid id)
            {
                var invoice = _db.ARInvoices.Find(id);
                if (invoice == null) return NotFound();
                invoice.Status = "Posted";
                invoice.PostedAt = DateTime.UtcNow;
                invoice.PostedBy = "system";
                await _db.SaveChangesAsync();
                return Ok(invoice.Id);
            }

            [HttpPost("ar/invoices/{id}/void")]
            public async Task<IActionResult> VoidARInvoice(Guid id, [FromBody] string reason)
            {
                var invoice = _db.ARInvoices.Find(id);
                if (invoice == null) return NotFound();
                invoice.Status = "Void";
                invoice.VoidedAt = DateTime.UtcNow;
                invoice.VoidedBy = "system";
                invoice.VoidReason = reason;
                await _db.SaveChangesAsync();
                return Ok(invoice.Id);
            }

            // AR: Payments
            [HttpGet("ar/payments")]
            public IActionResult GetARPayments([FromQuery] Guid branchId)
            {
                var payments = _db.ARPayments.Where(p => p.BranchId == branchId).ToList();
                return Ok(payments);
            }

            [HttpPost("ar/payments")]
            public async Task<IActionResult> CreateARPayment([FromBody] ARPayment payment)
            {
                _db.ARPayments.Add(payment);
                await _db.SaveChangesAsync();
                return Ok(payment.Id);
            }

            [HttpPost("ar/payments/{id}/post")]
            public async Task<IActionResult> PostARPayment(Guid id)
            {
                var payment = _db.ARPayments.Find(id);
                if (payment == null) return NotFound();
                payment.Status = "Posted";
                payment.PostedAt = DateTime.UtcNow;
                payment.PostedBy = "system";
                await _db.SaveChangesAsync();
                return Ok(payment.Id);
            }

            [HttpPost("ar/payments/{id}/void")]
            public async Task<IActionResult> VoidARPayment(Guid id, [FromBody] string reason)
            {
                var payment = _db.ARPayments.Find(id);
                if (payment == null) return NotFound();
                payment.Status = "Void";
                payment.VoidedAt = DateTime.UtcNow;
                payment.VoidedBy = "system";
                payment.VoidReason = reason;
                await _db.SaveChangesAsync();
                return Ok(payment.Id);
            }

            // AR: Sales Receipts
            [HttpGet("ar/sales-receipts")]
            public IActionResult GetSalesReceipts([FromQuery] Guid branchId)
            {
                // Placeholder: implement sales receipt logic
                return Ok();
            }

            [HttpPost("ar/sales-receipts")]
            public IActionResult CreateSalesReceipt()
            {
                // Placeholder: implement sales receipt creation
                return Ok();
            }

            // AR: Credit Memos
            [HttpGet("ar/credit-memos")]
            public IActionResult GetCreditMemos([FromQuery] Guid branchId)
            {
                var memos = _db.ARCreditMemos.Where(m => m.BranchId == branchId).ToList();
                return Ok(memos);
            }

            [HttpPost("ar/credit-memos")]
            public async Task<IActionResult> CreateCreditMemo([FromBody] ARCreditMemo memo)
            {
                _db.ARCreditMemos.Add(memo);
                await _db.SaveChangesAsync();
                return Ok(memo.Id);
            }

            [HttpPost("ar/credit-memos/{id}/post")]
            public async Task<IActionResult> PostCreditMemo(Guid id)
            {
                var memo = _db.ARCreditMemos.Find(id);
                if (memo == null) return NotFound();
                memo.Status = "Posted";
                memo.PostedAt = DateTime.UtcNow;
                memo.PostedBy = "system";
                await _db.SaveChangesAsync();
                return Ok(memo.Id);
            }

            [HttpPost("ar/credit-memos/{id}/void")]
            public async Task<IActionResult> VoidCreditMemo(Guid id, [FromBody] string reason)
            {
                var memo = _db.ARCreditMemos.Find(id);
                if (memo == null) return NotFound();
                memo.Status = "Void";
                memo.VoidedAt = DateTime.UtcNow;
                memo.VoidedBy = "system";
                memo.VoidReason = reason;
                await _db.SaveChangesAsync();
                return Ok(memo.Id);
            }

            // AR Reports
            [HttpGet("ar/reports/aging")]
            public IActionResult GetARAging([FromQuery] Guid branchId)
            {
                // Placeholder: implement AR aging logic
                return Ok();
            }

            [HttpGet("ar/reports/statement")]
            public IActionResult GetARStatement([FromQuery] Guid branchId, [FromQuery] Guid customerId)
            {
                // Placeholder: implement AR statement logic
                return Ok();
            }

            [HttpGet("ar/reports/balance-detail")]
            public IActionResult GetARBalanceDetail([FromQuery] Guid branchId, [FromQuery] Guid customerId)
            {
                // Placeholder: implement AR balance detail logic
                return Ok();
            }
                // AP: Vendors
                [HttpGet("ap/vendors")]
                public IActionResult GetVendors([FromQuery] Guid branchId)
                {
                    var vendors = _db.Vendors.Where(v => v.BranchId == branchId).ToList();
                    return Ok(vendors);
                }

                [HttpPost("ap/vendors")]
                public async Task<IActionResult> AddVendor([FromBody] Vendor vendor)
                {
                    _db.Vendors.Add(vendor);
                    await _db.SaveChangesAsync();
                    return Ok(vendor.Id);
                }

                [HttpPut("ap/vendors/{id}")]
                public async Task<IActionResult> EditVendor(Guid id, [FromBody] Vendor vendor)
                {
                    var existing = _db.Vendors.Find(id);
                    if (existing == null) return NotFound();
                    existing.Name = vendor.Name;
                    existing.Email = vendor.Email;
                    existing.Phone = vendor.Phone;
                    existing.Address = vendor.Address;
                    existing.Status = vendor.Status;
                    existing.UpdatedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync();
                    return Ok(existing.Id);
                }

                // AP: Bills
                [HttpGet("ap/bills")]
                public IActionResult GetAPBills([FromQuery] Guid branchId)
                {
                    var bills = _db.APBills.Where(b => b.BranchId == branchId).ToList();
                    return Ok(bills);
                }

                [HttpPost("ap/bills")]
                public async Task<IActionResult> CreateAPBill([FromBody] APBill bill)
                {
                    _db.APBills.Add(bill);
                    await _db.SaveChangesAsync();
                    return Ok(bill.Id);
                }

                [HttpPut("ap/bills/{id}")]
                public async Task<IActionResult> UpdateAPBill(Guid id, [FromBody] APBill bill)
                {
                    var existing = _db.APBills.Find(id);
                    if (existing == null) return NotFound();
                    existing.Status = bill.Status;
                    existing.Currency = bill.Currency;
                    existing.Subtotal = bill.Subtotal;
                    existing.TaxTotal = bill.TaxTotal;
                    existing.Total = bill.Total;
                    existing.PostedAt = bill.PostedAt;
                    existing.PostedBy = bill.PostedBy;
                    existing.VoidedAt = bill.VoidedAt;
                    existing.VoidedBy = bill.VoidedBy;
                    existing.VoidReason = bill.VoidReason;
                    await _db.SaveChangesAsync();
                    return Ok(existing.Id);
                }

                [HttpPost("ap/bills/{id}/post")]
                public async Task<IActionResult> PostAPBill(Guid id)
                {
                    var bill = _db.APBills.Find(id);
                    if (bill == null) return NotFound();
                    bill.Status = "Posted";
                    bill.PostedAt = DateTime.UtcNow;
                    bill.PostedBy = "system";
                    await _db.SaveChangesAsync();
                    return Ok(bill.Id);
                }

                [HttpPost("ap/bills/{id}/void")]
                public async Task<IActionResult> VoidAPBill(Guid id, [FromBody] string reason)
                {
                    var bill = _db.APBills.Find(id);
                    if (bill == null) return NotFound();
                    bill.Status = "Void";
                    bill.VoidedAt = DateTime.UtcNow;
                    bill.VoidedBy = "system";
                    bill.VoidReason = reason;
                    await _db.SaveChangesAsync();
                    return Ok(bill.Id);
                }

                // AP: Payments
                [HttpGet("ap/payments")]
                public IActionResult GetAPPayments([FromQuery] Guid branchId)
                {
                    var payments = _db.APPayments.Where(p => p.BranchId == branchId).ToList();
                    return Ok(payments);
                }

                [HttpPost("ap/payments")]
                public async Task<IActionResult> CreateAPPayment([FromBody] APPayment payment)
                {
                    _db.APPayments.Add(payment);
                    await _db.SaveChangesAsync();
                    return Ok(payment.Id);
                }

                [HttpPost("ap/payments/{id}/post")]
                public async Task<IActionResult> PostAPPayment(Guid id)
                {
                    var payment = _db.APPayments.Find(id);
                    if (payment == null) return NotFound();
                    payment.Status = "Posted";
                    payment.PostedAt = DateTime.UtcNow;
                    payment.PostedBy = "system";
                    await _db.SaveChangesAsync();
                    return Ok(payment.Id);
                }

                [HttpPost("ap/payments/{id}/void")]
                public async Task<IActionResult> VoidAPPayment(Guid id, [FromBody] string reason)
                {
                    var payment = _db.APPayments.Find(id);
                    if (payment == null) return NotFound();
                    payment.Status = "Void";
                    payment.VoidedAt = DateTime.UtcNow;
                    payment.VoidedBy = "system";
                    payment.VoidReason = reason;
                    await _db.SaveChangesAsync();
                    return Ok(payment.Id);
                }

                // AP: Credit Memos
                [HttpGet("ap/credit-memos")]

                public IActionResult GetAPCreditMemos([FromQuery] Guid branchId)
                {
                    var memos = _db.APVendorCredits.Where(m => m.BranchId == branchId).ToList();
                    return Ok(memos);
                }

                [HttpPost("ap/credit-memos")]

                public async Task<IActionResult> CreateAPCreditMemo([FromBody] APVendorCredit memo)
                {
                    _db.APVendorCredits.Add(memo);
                    await _db.SaveChangesAsync();
                    return Ok(memo.Id);
                }

                [HttpPost("ap/credit-memos/{id}/post")]

                public async Task<IActionResult> PostAPCreditMemo(Guid id)
                {
                    var memo = _db.APVendorCredits.Find(id);
                    if (memo == null) return NotFound();
                    memo.Status = "Posted";
                    memo.PostedAt = DateTime.UtcNow;
                    memo.PostedBy = "system";
                    await _db.SaveChangesAsync();
                    return Ok(memo.Id);
                }

                [HttpPost("ap/credit-memos/{id}/void")]

                public async Task<IActionResult> VoidAPCreditMemo(Guid id, [FromBody] string reason)
                {
                    var memo = _db.APVendorCredits.Find(id);
                    if (memo == null) return NotFound();
                    memo.Status = "Void";
                    memo.VoidedAt = DateTime.UtcNow;
                    memo.VoidedBy = "system";
                    memo.VoidReason = reason;
                    await _db.SaveChangesAsync();
                    return Ok(memo.Id);
                }

                // AP Reports
                [HttpGet("ap/reports/aging")]
                public IActionResult GetAPAging([FromQuery] Guid branchId)
                {
                    // Placeholder: implement AP aging logic
                    return Ok();
                }

                [HttpGet("ap/reports/statement")]
                public IActionResult GetAPStatement([FromQuery] Guid branchId, [FromQuery] Guid vendorId)
                {
                    // Placeholder: implement AP statement logic
                    return Ok();
                }

                [HttpGet("ap/reports/balance-detail")]
                public IActionResult GetAPBalanceDetail([FromQuery] Guid branchId, [FromQuery] Guid vendorId)
                {
                    // Placeholder: implement AP balance detail logic
                    return Ok();
                }
                    // Banking: Bank Accounts
                    [HttpGet("banking/accounts")]
                    public IActionResult GetBankAccounts([FromQuery] Guid branchId)
                    {
                        var accounts = _db.BankAccounts.Where(b => b.BranchId == branchId).ToList();
                        return Ok(accounts);
                    }

                    [HttpPost("banking/accounts")]
                    public async Task<IActionResult> AddBankAccount([FromBody] BankAccount account)
                    {
                        _db.BankAccounts.Add(account);
                        await _db.SaveChangesAsync();
                        return Ok(account.Id);
                    }

                    [HttpPut("banking/accounts/{id}")]
                    public async Task<IActionResult> EditBankAccount(Guid id, [FromBody] BankAccount account)
                    {
                        var existing = _db.BankAccounts.Find(id);
                        if (existing == null) return NotFound();
                        existing.Name = account.Name;
                        existing.AccountNumber = account.AccountNumber;
                        existing.BankName = account.BankName;
                        existing.Status = account.Status;
                        existing.UpdatedAt = DateTime.UtcNow;
                        await _db.SaveChangesAsync();
                        return Ok(existing.Id);
                    }

                    // Banking: Transactions
                    [HttpGet("banking/transactions")]
                    public IActionResult GetBankTransactions([FromQuery] Guid branchId)
                    {
                        var transactions = _db.BankTransactions.Where(t => t.BranchId == branchId).ToList();
                        return Ok(transactions);
                    }

                    [HttpPost("banking/transactions")]
                    public async Task<IActionResult> AddBankTransaction([FromBody] BankTransaction transaction)
                    {
                        _db.BankTransactions.Add(transaction);
                        await _db.SaveChangesAsync();
                        return Ok(transaction.Id);
                    }

                    // Banking: Statements
                    [HttpGet("banking/statements")]
                    public IActionResult GetBankStatements([FromQuery] Guid branchId)
                    {
                        var statements = _db.BankStatements.Where(s => s.BranchId == branchId).ToList();
                        return Ok(statements);
                    }

                    [HttpPost("banking/statements")]
                    public async Task<IActionResult> AddBankStatement([FromBody] BankStatement statement)
                    {
                        _db.BankStatements.Add(statement);
                        await _db.SaveChangesAsync();
                        return Ok(statement.Id);
                    }

                    // Banking: Reconciliation
                    [HttpGet("banking/reconciliations")]

                    public IActionResult GetBankReconciliations([FromQuery] Guid branchId)
                    {
                        var reconciliations = _db.BankReconciliationSessions.Where(r => r.BankAccountId == branchId).ToList();
                        return Ok(reconciliations);
                    }

                    [HttpPost("banking/reconciliations")]

                    public async Task<IActionResult> AddBankReconciliation([FromBody] BankReconciliationSession reconciliation)
                    {
                        _db.BankReconciliationSessions.Add(reconciliation);
                        await _db.SaveChangesAsync();
                        return Ok(reconciliation.Id);
                    }

                    // Banking Reports
                    [HttpGet("banking/reports/balance")]
                    public IActionResult GetBankBalance([FromQuery] Guid branchId, [FromQuery] Guid accountId)
                    {
                        // Placeholder: implement bank balance logic
                        return Ok();
                    }

                    [HttpGet("banking/reports/statement")]
                    public IActionResult GetBankAccountStatement([FromQuery] Guid branchId, [FromQuery] Guid accountId)
                    {
                        // Placeholder: implement bank account statement logic
                        return Ok();
                    }
                        // Reports: Financial Statements
                        [HttpGet("reports/income-statement")]
                        public IActionResult GetIncomeStatement([FromQuery] Guid branchId, [FromQuery] DateTime from, [FromQuery] DateTime to)
                        {
                            // Placeholder: implement income statement logic
                            return Ok();
                        }

                        [HttpGet("reports/balance-sheet")]
                        public IActionResult GetBalanceSheet([FromQuery] Guid branchId, [FromQuery] DateTime asOf)
                        {
                            // Placeholder: implement balance sheet logic
                            return Ok();
                        }

                        [HttpGet("reports/cash-flow")]
                        public IActionResult GetCashFlow([FromQuery] Guid branchId, [FromQuery] DateTime from, [FromQuery] DateTime to)
                        {
                            // Placeholder: implement cash flow logic
                            return Ok();
                        }

                        // Reports: VAT
                        [HttpGet("reports/vat-summary")]
                        public IActionResult GetVATSummary([FromQuery] Guid branchId, [FromQuery] DateTime from, [FromQuery] DateTime to)
                        {
                            // Placeholder: implement VAT summary logic
                            return Ok();
                        }

                        [HttpGet("reports/vat-detail")]
                        public IActionResult GetVATDetail([FromQuery] Guid branchId, [FromQuery] DateTime from, [FromQuery] DateTime to)
                        {
                            // Placeholder: implement VAT detail logic
                            return Ok();
                        }

                        // Reports: Audit Logs
                        [HttpGet("reports/audit-log")]
                        public IActionResult GetAuditLog([FromQuery] Guid branchId, [FromQuery] DateTime from, [FromQuery] DateTime to)
                        {
                            var logs = _db.AuditLogs.Where(l => l.BranchId == branchId && l.EventDate >= from && l.EventDate <= to).ToList();
                            return Ok(logs);
                        }
                            // Accountant Tools
                            [HttpPost("tools/periods/close")]
                            public async Task<IActionResult> CloseFiscalPeriod([FromBody] FiscalPeriod period)
                            {
                                var fp = _db.FiscalPeriods.FirstOrDefault(p => p.BranchId == period.BranchId && p.Year == period.Year && p.Month == period.Month);
                                if (fp == null) return NotFound();
                                fp.Status = "CLOSED";
                                fp.ClosedAt = DateTime.UtcNow;
                                fp.ClosedBy = period.ClosedBy;
                                await _db.SaveChangesAsync();
                                return Ok(fp.Id);
                            }

                            [HttpPost("tools/journals/{id}/reverse")]
                            public async Task<IActionResult> ReverseJournalEntry(Guid id)
                            {
                                var original = _db.GLJournals.Find(id);
                                if (original == null) return NotFound();
                                var reversal = new GLJournal
                                {
                                    Id = Guid.NewGuid(),
                                    BranchId = original.BranchId,
                                    DocType = original.DocType,
                                    DocId = original.DocId,
                                    DocNo = original.DocNo,
                                    Memo = "Reversal of " + original.Id,
                                    PostedAt = DateTime.UtcNow,
                                    PostedBy = original.PostedBy,
                                    ReversalOfId = original.Id
                                };
                                _db.GLJournals.Add(reversal);
                                await _db.SaveChangesAsync();
                                return Ok(reversal.Id);
                            }

                            [HttpPost("tools/audit")]
                            public IActionResult RunAudit([FromQuery] Guid branchId)
                            {
                                // Placeholder: implement audit utility logic
                                return Ok();
                            }

                            [HttpGet("tools/trial-balance/util")]
                            public IActionResult TrialBalanceUtility([FromQuery] Guid branchId, [FromQuery] DateTime from, [FromQuery] DateTime to)
                            {
                                // Placeholder: implement trial balance utility logic
                                return Ok();
                            }
        // ...existing code...
    }
}
