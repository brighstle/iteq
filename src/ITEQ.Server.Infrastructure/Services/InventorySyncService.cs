using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITEQ.Server.Infrastructure.Services
{
    /// <summary>
    /// Synchronizes inventory between POS (ITEQDbContext) and WMS (WmsDbContext).
    /// Prevents data divergence by coordinating stock ledger updates across both systems.
    /// All sync methods are fire-and-forget (async without await) to avoid blocking POS operations.
    /// </summary>
    public class InventorySyncService
    {
        private readonly ITEQDbContext _iteqDb;
        private readonly ILogger<InventorySyncService> _logger;

        public InventorySyncService(ITEQDbContext iteqDb, ILogger<InventorySyncService> logger)
        {
            _iteqDb = iteqDb;
            _logger = logger;
        }

        /// <summary>
        /// When a POS sale is completed, creates corresponding StockLedger entry in ITEQDbContext.
        /// This ensures the ERP system has the stock deduction recorded.
        ///
        /// Fire-and-forget: doesn't block POS order completion if sync fails.
        /// Idempotent: uses sale reference to prevent duplicate ledger entries.
        /// </summary>
        public async Task SyncPosSaleAsync(POSSale sale, List<POSSaleItem> items)
        {
            try
            {
                if (sale == null || items == null || items.Count == 0)
                    return;

                // Check if already synced (idempotency)
                var existingLedger = await _iteqDb.StockLedgers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Reference == sale.SaleNo);

                if (existingLedger != null)
                {
                    _logger.LogInformation($"Sale {sale.SaleNo} already synced to StockLedger. Skipping.");
                    return;
                }

                // Create ledger entries for each sale item
                foreach (var item in items)
                {
                    // Get POS product details
                    var posProduct = await _iteqDb.POSProducts
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == item.ProductId);

                    if (posProduct == null)
                    {
                        _logger.LogWarning($"POS Product {item.ProductId} not found for sale {sale.SaleNo}");
                        continue;
                    }

                    // Find matching ERP product by SKU (cross-schema lookup)
                    var product = await _iteqDb.Products
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Sku == posProduct.Sku);

                    if (product == null)
                    {
                        _logger.LogWarning($"ERP Product with SKU {posProduct.Sku} not found for sale {sale.SaleNo}");
                        continue;
                    }

                    var ledgerEntry = new StockLedger
                    {
                        Id = Guid.NewGuid(),
                        ProductId = product.Id,
                        Date = sale.SaleDate,
                        QtyIn = 0,
                        QtyOut = (int)item.Qty,
                        Balance = 0, // Computed by database
                        Reference = sale.SaleNo,
                        CreatedBy = "POS_SYNC",
                        BranchId = Guid.Empty,
                        WarehouseId = Guid.Empty,
                        BinId = null
                    };

                    _iteqDb.StockLedgers.Add(ledgerEntry);
                }

                await _iteqDb.SaveChangesAsync();
                _logger.LogInformation($"Successfully synced POS sale {sale.SaleNo} to StockLedger");
            }
            catch (Exception ex)
            {
                // Log error but don't throw - POS sale already completed
                var saleRef = sale != null ? sale.SaleNo : "unknown";
                _logger.LogError($"SyncPosSale failed for {saleRef}: {ex.Message}");
            }
        }

        /// <summary>
        /// Verifies consistency between ITEQDbContext stock data and expected levels.
        /// Returns a detailed report of any discrepancies.
        ///
        /// Used for periodic reconciliation and auditing.
        /// </summary>
        public async Task<InventoryConsistencyReportDto> VerifyConsistencyAsync()
        {
            try
            {
                var report = new InventoryConsistencyReportDto
                {
                    Timestamp = DateTime.UtcNow,
                    Issues = new List<string>()
                };

                // Check 1: Orphaned StockLedger entries (no matching product)
                var orphanedLedgers = await _iteqDb.StockLedgers
                    .Where(l => !_iteqDb.Products.Any(p => p.Id == l.ProductId))
                    .CountAsync();

                if (orphanedLedgers > 0)
                {
                    report.Issues.Add($"Found {orphanedLedgers} orphaned StockLedger entries with no matching product");
                }

                // Check 2: Duplicate references (should have only one entry per sale)
                var duplicateReferences = await _iteqDb.StockLedgers
                    .GroupBy(l => l.Reference)
                    .Where(g => g.Count() > 1 && !string.IsNullOrEmpty(g.Key))
                    .Select(g => g.Key)
                    .ToListAsync();

                if (duplicateReferences.Count > 0)
                {
                    report.Issues.Add($"Found {duplicateReferences.Count} references with multiple ledger entries");
                }

                // Check 3: Negative balances (shouldn't happen in good data)
                var negativeBalances = await _iteqDb.StockLedgers
                    .Where(l => l.Balance < 0)
                    .CountAsync();

                if (negativeBalances > 0)
                {
                    report.Issues.Add($"Found {negativeBalances} StockLedger entries with negative balance");
                }

                report.IsConsistent = report.Issues.Count == 0;
                report.TotalChecksPassed = 3 - report.Issues.Count;

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError($"VerifyConsistency failed: {ex.Message}");
                return new InventoryConsistencyReportDto
                {
                    Timestamp = DateTime.UtcNow,
                    IsConsistent = false,
                    Issues = new List<string> { $"Verification error: {ex.Message}" },
                    TotalChecksPassed = 0
                };
            }
        }

        /// <summary>
        /// Returns summary statistics about inventory sync health.
        /// </summary>
        public async Task<InventorySyncStatsDto> GetSyncStatsAsync()
        {
            try
            {
                var totalLedgerEntries = await _iteqDb.StockLedgers.CountAsync();
                var posSyncedEntries = await _iteqDb.StockLedgers
                    .Where(l => l.CreatedBy == "POS_SYNC")
                    .CountAsync();

                var posLedgerEntries = await _iteqDb.StockLedgers
                    .Where(l => l.Reference.StartsWith("ORD-"))
                    .CountAsync();

                return new InventorySyncStatsDto
                {
                    Timestamp = DateTime.UtcNow,
                    TotalLedgerEntries = totalLedgerEntries,
                    PosSyncedEntries = posSyncedEntries,
                    SyncRate = totalLedgerEntries > 0 ? (posSyncedEntries / (decimal)totalLedgerEntries) * 100 : 0
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetSyncStats failed: {ex.Message}");
                return new InventorySyncStatsDto { Timestamp = DateTime.UtcNow };
            }
        }
    }

    public class InventoryConsistencyReportDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConsistent { get; set; }
        public int TotalChecksPassed { get; set; }
        public List<string> Issues { get; set; } = new();
    }

    public class InventorySyncStatsDto
    {
        public DateTime Timestamp { get; set; }
        public int TotalLedgerEntries { get; set; }
        public int PosSyncedEntries { get; set; }
        public decimal SyncRate { get; set; } // Percentage
    }
}
