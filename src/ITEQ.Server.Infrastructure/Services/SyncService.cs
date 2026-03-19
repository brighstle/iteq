using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class SyncService
    {
        private readonly ITEQDbContext _db;

        public SyncService(ITEQDbContext db) => _db = db;

        /// <summary>
        /// Syncs a POS sale to ERP systems: StockLedger, GL, Payments, LoadingSheets
        /// Called after POSSale is successfully created
        /// </summary>
        public async Task SyncSaleToErpAsync(POSSale sale, List<POSSaleItem> items, List<POSPayment> payments)
        {
            try
            {
                // 1. Sync inventory - for each sale item, create ERP StockLedger entry
                foreach (var item in items)
                {
                    var posProduct = await _db.POSProducts
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == item.ProductId);

                    if (posProduct == null) continue;

                    // Find matching ERP product by SKU
                    var erpProduct = await _db.Products
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Sku == posProduct.Sku);

                    if (erpProduct != null)
                    {
                        // Create StockLedger entry (QtyOut for the sale)
                        var ledgerEntry = new StockLedger
                        {
                            Id = Guid.NewGuid(),
                            ProductId = erpProduct.Id,
                            Date = sale.SaleDate,
                            QtyIn = 0,
                            QtyOut = (int)item.Qty,
                            Balance = 0, // Will be computed by DB
                            Reference = sale.SaleNo,
                            CreatedBy = "POS",
                            BranchId = Guid.Empty, // Default branch
                            WarehouseId = Guid.Empty, // Default warehouse
                            BinId = null
                        };
                        _db.StockLedgers.Add(ledgerEntry);
                    }
                }

                // 2. Create GL Journal for the sale (only if payments exist)
                if (payments.Count > 0)
                {
                    var totalPayment = payments.Sum(p => p.Amount);
                    var journal = new GLJournal
                    {
                        Id = Guid.NewGuid(),
                        Date = sale.SaleDate,
                        Reference = sale.SaleNo,
                        Description = $"POS Sale {sale.SaleNo}",
                        BranchId = Guid.Empty // Default branch
                    };
                    _db.GLJournals.Add(journal);
                    await _db.SaveChangesAsync(); // Save journal first to get ID

                    var entries = new List<GLEntry>();

                    // Debit Cash (account code 1000) or Bank/MPesa (1001/1002)
                    foreach (var payment in payments)
                    {
                        var accountCode = payment.Method.ToLower() switch
                        {
                            "cash" => "1000",
                            "mpesa" => "1002",
                            "card" => "1001",
                            _ => "1000"
                        };

                        var account = await _db.ChartOfAccounts
                            .FirstOrDefaultAsync(a => a.Code == accountCode);

                        if (account != null)
                        {
                            entries.Add(new GLEntry
                            {
                                Id = Guid.NewGuid(),
                                JournalId = journal.Id,
                                AccountId = account.Id,
                                Debit = payment.Amount,
                                Credit = 0,
                                Description = $"Payment - {payment.Method}"
                            });
                        }
                    }

                    // Credit Sales Revenue (account code 4000)
                    var revenueAccount = await _db.ChartOfAccounts
                        .FirstOrDefaultAsync(a => a.Code == "4000");
                    if (revenueAccount != null)
                    {
                        entries.Add(new GLEntry
                        {
                            Id = Guid.NewGuid(),
                            JournalId = journal.Id,
                            AccountId = revenueAccount.Id,
                            Debit = 0,
                            Credit = sale.Subtotal,
                            Description = "Sales Revenue"
                        });
                    }

                    // Tax Payable (if tax present)
                    if (sale.TaxTotal > 0)
                    {
                        var taxAccount = await _db.ChartOfAccounts
                            .FirstOrDefaultAsync(a => a.Code == "2200");
                        if (taxAccount != null)
                        {
                            entries.Add(new GLEntry
                            {
                                Id = Guid.NewGuid(),
                                JournalId = journal.Id,
                                AccountId = taxAccount.Id,
                                Debit = 0,
                                Credit = sale.TaxTotal,
                                Description = "Sales Tax Payable"
                            });
                        }
                    }

                    _db.GLEntries.AddRange(entries);
                }

                // 3. Create ERP Payment record (for customer credit sales)
                if (sale.CustomerId.HasValue && sale.CustomerId > 0)
                {
                    var totalPayment = payments.Sum(p => p.Amount);
                    var paymentMethod = payments.FirstOrDefault()?.Method ?? "CASH";

                    // Try to find ERP customer by looking for one with matching attributes
                    // For now, create a payment record - in a real system, you'd match by customer code
                    var erpPayment = new Payment
                    {
                        Id = Guid.NewGuid(),
                        CustomerId = Guid.Empty, // Would need customer matching logic
                        Amount = totalPayment,
                        PaymentDate = sale.SaleDate,
                        Method = paymentMethod,
                        Reference = sale.SaleNo,
                        BranchId = Guid.Empty
                    };
                    _db.Payments.Add(erpPayment);
                }

                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Log error but don't throw - sync failure shouldn't fail the sale
                System.Diagnostics.Debug.WriteLine($"SyncSaleToErp failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Syncs ERP stock receipt to POS inventory
        /// Called after ERP stock-in is successfully recorded
        /// </summary>
        public async Task SyncStockinToPosAsync(Guid erpProductId, int quantity, string reference)
        {
            try
            {
                // 1. Find ERP product
                var erpProduct = await _db.Products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == erpProductId);

                if (erpProduct == null || string.IsNullOrEmpty(erpProduct.Sku))
                    return;

                // 2. Find matching POS product by SKU
                var posProduct = await _db.POSProducts
                    .FirstOrDefaultAsync(p => p.Sku == erpProduct.Sku);

                if (posProduct == null)
                    return;

                // 3. Update or create POSInventory (use default store ID = 1)
                const long defaultStoreId = 1;
                var inventory = await _db.POSInventories
                    .FirstOrDefaultAsync(i => i.StoreId == defaultStoreId && i.ProductId == posProduct.Id);

                if (inventory != null)
                {
                    inventory.QtyOnHand += quantity;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    _db.POSInventories.Update(inventory);
                }
                else
                {
                    // Create new inventory record
                    inventory = new POSInventory
                    {
                        StoreId = defaultStoreId,
                        ProductId = posProduct.Id,
                        QtyOnHand = quantity,
                        LastCountDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    _db.POSInventories.Add(inventory);
                }

                // 4. Create POSStockMove record
                var stockMove = new POSStockMove
                {
                    Id = 0, // Auto-generated
                    ProductId = posProduct.Id,
                    StoreId = defaultStoreId,
                    MoveType = "RECEIVE_IN",
                    Qty = quantity,
                    UnitCost = erpProduct.CostPrice,
                    ReferenceType = "GRN",
                    ReferenceId = reference,
                    Notes = $"ERP Stock Receipt: {reference}",
                    MoveDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                _db.POSStockMoves.Add(stockMove);

                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Log error but don't throw
                System.Diagnostics.Debug.WriteLine($"SyncStockinToPos failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Creates a LoadingSheet when a POS order is placed
        /// Called after POS order Status=ORDER is created
        /// </summary>
        public async Task CreateLoadingSheetAsync(POSSale order)
        {
            try
            {
                var loadingSheet = new LoadingSheet
                {
                    Id = Guid.NewGuid(),
                    Reference = $"LS-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
                    OrderRef = order.SaleNo,
                    Status = "PENDING",
                    PlannedDate = DateTime.UtcNow.AddDays(1), // Default next day
                    BranchId = Guid.Empty, // Default branch
                    CreatedAt = DateTime.UtcNow
                };

                _db.LoadingSheets.Add(loadingSheet);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CreateLoadingSheet failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Cancels a LoadingSheet when a POS order is voided
        /// Called after POS order Status=VOID is set
        /// </summary>
        public async Task CancelLoadingSheetAsync(string orderRef)
        {
            try
            {
                var sheet = await _db.LoadingSheets
                    .FirstOrDefaultAsync(l => l.OrderRef == orderRef);
                if (sheet != null && sheet.Status == "PENDING")
                {
                    sheet.Status = "CANCELLED";
                    await _db.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CancelLoadingSheet failed: {ex.Message}");
            }
        }
    }
}
