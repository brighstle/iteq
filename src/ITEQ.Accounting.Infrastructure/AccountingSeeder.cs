using System;
using System.Collections.Generic;
using System.Linq;
using ITEQ.Accounting.Domain.Entities;

namespace ITEQ.Accounting.Infrastructure
{
    public static class AccountingSeeder
    {
        public static void Seed(AccountingDbContext db)
        {
            // Seed Chart of Accounts for branch 1
            if (!db.ChartOfAccounts.Any())
            {
                var branchId = Guid.NewGuid(); // Replace with actual branchId if available
                db.ChartOfAccounts.AddRange(new[]
                {
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "1000", Name = "Cash", Type = "Asset" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "1010", Name = "Bank", Type = "Asset" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "1020", Name = "Inventory Asset", Type = "Asset" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "1100", Name = "Accounts Receivable", Type = "Asset" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "2000", Name = "Accounts Payable", Type = "Liability" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "2100", Name = "VAT Output Payable", Type = "Liability" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "2110", Name = "VAT Input Receivable", Type = "Liability" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "3000", Name = "Sales Income", Type = "Income" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "4000", Name = "COGS", Type = "Expense" },
                    new ChartOfAccount { Id = Guid.NewGuid(), BranchId = branchId, AccountCode = "4010", Name = "Inventory Shrinkage", Type = "Expense" }
                });
            }
            // Seed Fiscal Periods for current year/month as OPEN
            var now = DateTime.UtcNow;
            if (!db.FiscalPeriods.Any())
            {
                db.FiscalPeriods.Add(new FiscalPeriod
                {
                    Id = Guid.NewGuid(),
                    BranchId = db.ChartOfAccounts.FirstOrDefault()?.BranchId ?? Guid.NewGuid(),
                    Year = now.Year,
                    Month = now.Month,
                    Status = "OPEN"
                });
            }
            db.SaveChanges();
        }
    }
}
