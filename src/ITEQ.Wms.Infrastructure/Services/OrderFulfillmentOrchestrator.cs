using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Orchestrates complete order fulfillment workflow:
    /// Sales Order → Wave → Pick → LoadingSheet → Dispatch → Invoice → GL Posting
    /// </summary>
    public class OrderFulfillmentOrchestrator
    {
        private readonly WmsDbContext _wmsDb;
        private readonly ITEQDbContext _serverDb;
        private readonly LoadingSheetService _loadingSheetService;
        private readonly DeliveryConfirmationService _deliveryService;

        public OrderFulfillmentOrchestrator(
            WmsDbContext wmsDb,
            ITEQDbContext serverDb,
            LoadingSheetService loadingSheetService,
            DeliveryConfirmationService deliveryService)
        {
            _wmsDb = wmsDb;
            _serverDb = serverDb;
            _loadingSheetService = loadingSheetService;
            _deliveryService = deliveryService;
        }

        /// <summary>
        /// Complete fulfillment workflow on dispatch:
        /// 1. Post stock ledger (inventory deduction)
        /// 2. Create GL journal entries (WMS_DISPATCH event)
        /// 3. Create AR invoice (if not exists)
        /// 4. Create delivery confirmation (POD tracking)
        /// </summary>
        public async Task<OrderFulfillmentResult> DispatchAndPostAsync(
            Guid loadingSheetId,
            Guid warehouseId,
            Guid branchId,
            string dispatchedBy)
        {
            var result = new OrderFulfillmentResult();

            try
            {
                // Step 1: Get loading sheet and validate
                var sheet = await _wmsDb.LoadingSheets
                    .Include(s => s.Orders)
                    .Include(s => s.Packages)
                    .FirstOrDefaultAsync(s => s.Id == loadingSheetId);

                if (sheet == null)
                    throw new Exception("Loading sheet not found");

                if (sheet.Status != "Planned" && sheet.Status != "Dispatched")
                    throw new Exception($"Cannot dispatch loading sheet with status {sheet.Status}");

                result.LoadingSheetNo = sheet.LoadingSheetNo;

                // Step 2: Mark loading sheet as dispatched (required before creating delivery confirmations)
                sheet.Status = "Dispatched";
                sheet.DispatchedAt = DateTime.UtcNow;
                await _wmsDb.SaveChangesAsync();

                // Step 3: Post stock ledger (inventory deduction)
                await PostStockLedgerAsync(sheet, warehouseId, branchId);
                result.StockLedgerPosted = true;

                // Step 4: Create GL journal entries for dispatch
                await CreateGLJournalEntriesAsync(sheet, branchId, dispatchedBy);
                result.GLJournalPosted = true;

                // Step 5: Create/update AR invoices for all orders
                foreach (var order in sheet.Orders)
                {
                    await CreateARInvoiceAsync(order.OrderId, branchId, sheet.LoadingSheetNo);
                    result.InvoicesCreated++;
                }

                // Step 6: Create delivery confirmation records (requires dispatched status)
                foreach (var order in sheet.Orders)
                {
                    var confirmation = await _deliveryService.CreateDeliveryConfirmationAsync(
                        loadingSheetId,
                        dispatchedBy);
                    result.DeliveryConfirmationsCreated++;
                }

                result.Success = true;
                result.Message = $"Order fulfillment complete: {result.StockLedgerPosted}, GL posted, {result.InvoicesCreated} invoices, {result.DeliveryConfirmationsCreated} POD records";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
                result.Exception = ex;
            }

            return result;
        }

        /// <summary>
        /// Post GL journal entries for WMS_DISPATCH event
        /// </summary>
        private async Task CreateGLJournalEntriesAsync(ITEQ.Wms.Domain.Entities.LoadingSheet sheet, Guid branchId, string postedBy)
        {
            // Get package IDs from loading sheet
            var packageIds = sheet.Packages.Select(p => p.PackageId).ToList();

            // Get all package lines for these packages
            var packageLines = await _wmsDb.PackageLines
                .Where(l => packageIds.Contains(l.PackageId))
                .ToListAsync();

            var totalQty = packageLines.Sum(l => l.Qty);
            if (totalQty == 0)
                return; // Nothing to post

            // Get product details for dispatch posting
            var productIds = packageLines.Select(l => l.ProductId).Distinct();
            var products = await _serverDb.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();

            // Create GL journal header
            var journal = new GLJournal
            {
                Id = Guid.NewGuid(),
                BranchId = branchId,
                Date = DateTime.UtcNow,
                Reference = sheet.LoadingSheetNo,
                Description = $"Dispatch {sheet.LoadingSheetNo}",
                Entries = new List<GLEntry>()
            };

            // Create GL entries for each package line
            decimal totalAmount = 0m;
            foreach (var line in packageLines)
            {
                var product = products.FirstOrDefault(p => p.Id == line.ProductId);
                if (product == null) continue;

                var lineAmount = line.Qty * (product.CostPrice > 0 ? product.CostPrice : product.SellPrice);
                totalAmount += lineAmount;

                // Create GL entry
                var entry = new GLEntry
                {
                    Id = Guid.NewGuid(),
                    JournalId = journal.Id,
                    AccountId = product.Id, // TODO: Map to COGS account from posting profile
                    Debit = lineAmount,
                    Credit = 0,
                    Description = $"Dispatch {product.Name ?? product.Sku} qty {line.Qty}"
                };

                journal.Entries?.Add(entry);
            }

            // Only save if there are entries
            if (totalAmount > 0)
            {
                _serverDb.GLJournals.Add(journal);
                await _serverDb.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Create AR invoice for a sales order if not already exists
        /// </summary>
        private async Task<Invoice> CreateARInvoiceAsync(Guid orderId, Guid branchId, string loadingSheetNo)
        {
            // Check if invoice already exists for this order
            var existingInvoice = await _serverDb.Invoices
                .FirstOrDefaultAsync(i => i.SalesOrderId == orderId);

            if (existingInvoice != null)
                return existingInvoice;

            // Get sales order
            var order = await _serverDb.SalesOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                throw new Exception($"Sales order {orderId} not found");

            // Create invoice
            var invoice = new Invoice
            {
                Id = Guid.NewGuid(),
                CustomerId = order.CustomerId,
                SalesOrderId = orderId,
                InvoiceDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(30), // Default 30-day terms
                Reference = $"INV-{loadingSheetNo}",
                Status = "OPEN",
                Amount = order.Total,
                AmountPaid = 0,
                BranchId = branchId
            };

            _serverDb.Invoices.Add(invoice);
            await _serverDb.SaveChangesAsync();

            return invoice;
        }

        /// <summary>
        /// Post stock ledger entries for dispatch
        /// </summary>
        private async Task PostStockLedgerAsync(ITEQ.Wms.Domain.Entities.LoadingSheet sheet, Guid warehouseId, Guid branchId)
        {
            var packages = sheet.Packages.ToList();
            foreach (var package in packages)
            {
                var packageLines = await _wmsDb.PackageLines
                    .Where(l => l.PackageId == package.PackageId)
                    .ToListAsync();

                foreach (var line in packageLines)
                {
                    var previousBalance = await _serverDb.StockLedgers
                        .Where(l => l.ProductId == line.ProductId && l.WarehouseId == warehouseId)
                        .SumAsync(l => l.QtyIn - l.QtyOut);

                    var ledgerEntry = new StockLedger
                    {
                        Id = Guid.NewGuid(),
                        ProductId = line.ProductId,
                        WarehouseId = warehouseId,
                        BinId = null,
                        Date = DateTime.UtcNow,
                        QtyIn = 0,
                        QtyOut = line.Qty,
                        Balance = previousBalance - line.Qty,
                        BranchId = branchId,
                        Reference = sheet.LoadingSheetNo,
                        CreatedBy = sheet.CreatedBy
                    };

                    _serverDb.StockLedgers.Add(ledgerEntry);
                }
            }

            await _serverDb.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Result of order fulfillment operation
    /// </summary>
    public class OrderFulfillmentResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string LoadingSheetNo { get; set; } = string.Empty;
        public bool StockLedgerPosted { get; set; }
        public bool GLJournalPosted { get; set; }
        public int InvoicesCreated { get; set; }
        public int DeliveryConfirmationsCreated { get; set; }
        public Exception? Exception { get; set; }
    }
}
