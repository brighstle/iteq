using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Accounting.Infrastructure;
using ITEQ.Accounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Integration
{
    public static class AccountingIntegration
    {
        public static async Task<Guid> PostGoodsReceiptAsync(AccountingDbContext db, Guid branchId, Guid receiptId, string receiptNo, decimal amount)
        {
            var orchestrator = new AccountingPostingOrchestrator(db);
            var lines = new List<PostingLine>
            {
                new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "Inventory Asset"), Debit = amount, Credit = 0 },
                new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "Inventory Clearing"), Debit = 0, Credit = amount }
            };
            return await orchestrator.PostDocumentAsync("WMS_GOODS_RECEIPT", branchId, "WMS_GOODS_RECEIPT", receiptId, receiptNo, "Goods receipt", DateTime.UtcNow, lines);
        }

        public static async Task<Guid> PostDispatchAsync(AccountingDbContext db, Guid branchId, Guid dispatchId, string dispatchNo, decimal amount)
        {
            var orchestrator = new AccountingPostingOrchestrator(db);
            var lines = new List<PostingLine>
            {
                new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "COGS"), Debit = amount, Credit = 0 },
                new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "Inventory Asset"), Debit = 0, Credit = amount }
            };
            return await orchestrator.PostDocumentAsync("WMS_DISPATCH", branchId, "WMS_DISPATCH", dispatchId, dispatchNo, "Dispatch", DateTime.UtcNow, lines);
        }

        public static async Task<Guid> PostStockAdjustmentAsync(AccountingDbContext db, Guid branchId, Guid adjustmentId, string adjustmentNo, decimal amount, bool isIncrease)
        {
            var orchestrator = new AccountingPostingOrchestrator(db);
            var lines = isIncrease
                ? new List<PostingLine>
                {
                    new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "Inventory Asset"), Debit = amount, Credit = 0 },
                    new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "Inventory Clearing"), Debit = 0, Credit = amount }
                }
                : new List<PostingLine>
                {
                    new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "Inventory Shrinkage"), Debit = amount, Credit = 0 },
                    new PostingLine { AccountId = await GetAccountIdAsync(db, branchId, "Inventory Asset"), Debit = 0, Credit = amount }
                };
            var eventCode = isIncrease ? "WMS_STOCK_ADJUSTMENT_INCREASE" : "WMS_STOCK_ADJUSTMENT_DECREASE";
            var memo = isIncrease ? "Stock adjustment increase" : "Stock adjustment decrease";
            return await orchestrator.PostDocumentAsync(eventCode, branchId, eventCode, adjustmentId, adjustmentNo, memo, DateTime.UtcNow, lines);
        }

        private static async Task<Guid> GetAccountIdAsync(AccountingDbContext db, Guid branchId, string accountName)
        {
            var account = await db.ChartOfAccounts
                .Where(a => a.BranchId == branchId && a.Name == accountName && a.IsActive)
                .FirstOrDefaultAsync();
            if (account == null) throw new InvalidOperationException($"Account '{accountName}' not found for branch {branchId}");
            return account.Id;
        }
    }
}
