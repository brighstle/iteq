using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.DTOs.Imports;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITEQ.Server.Infrastructure.Services.Imports
{
    /// <summary>
    /// Imports QuickBooks POS exported CSV files (Customers, Inventory Items, Vendors)
    /// into the corresponding ITEQ PostgreSQL tables using EF Core.
    ///
    /// De-duplication strategy:
    ///   Customers : matched by Code (Account No); auto-generated slug if blank.
    ///   Vendors   : matched by Code (Account No); auto-generated slug if blank.
    ///   Products  : matched by SKU; auto-generated slug if blank.
    ///
    /// Existing records are UPDATED with imported values (non-blank fields only).
    /// New records are INSERTED in batches of <see cref="BatchSize"/> for performance.
    /// Opening stock entries (StockEntry) are created for products with Qty On Hand > 0,
    /// but only once per product (reference = "QB_IMPORT").
    /// </summary>
    public class QuickBooksImportService
    {
        private const int BatchSize = 50;

        private readonly ITEQDbContext _db;
        private readonly ILogger<QuickBooksImportService> _logger;

        public QuickBooksImportService(ITEQDbContext db, ILogger<QuickBooksImportService> logger)
        {
            _db     = db;
            _logger = logger;
        }

        // ─────────────────────────────────────────────────────────────
        // PUBLIC: Customers
        // ─────────────────────────────────────────────────────────────

        public async Task<ImportResult> ImportCustomersAsync(
            Stream csvStream, CancellationToken ct = default)
        {
            var result = new ImportResult { Entity = "Customers" };
            List<Dictionary<string, string>> rawRows;

            try
            {
                rawRows = CsvParserHelper.ParseStream(csvStream);
            }
            catch (Exception ex)
            {
                result.AddError($"CSV parse failed: {ex.Message}");
                return result;
            }

            result.TotalRows = rawRows.Count;
            _logger.LogInformation(
                "[QB Import] Customers: {Count} rows parsed from CSV.", rawRows.Count);

            // Load all existing codes once to avoid per-row round-trips on the INSERT path
            var existingCodes = (await _db.Customers
                .AsNoTracking()
                .Select(c => c.Code.ToLower())
                .ToListAsync(ct))
                .ToHashSet(System.StringComparer.Ordinal);

            var insertBatch = new List<Customer>();

            foreach (var raw in rawRows)
            {
                var row = QuickBooksFieldMapper.ToCustomerRow(raw);

                if (!row.IsValid)
                {
                    result.AddSkip(row.ValidationError ?? "Invalid row");
                    continue;
                }

                var code = string.IsNullOrWhiteSpace(row.Code)
                    ? Slugify(row.Name) : row.Code;

                try
                {
                    if (existingCodes.Contains(code.ToLower()))
                    {
                        // ── UPDATE ──────────────────────────────────────────
                        var existing = await _db.Customers
                            .FirstOrDefaultAsync(c => c.Code.ToLower() == code.ToLower(), ct);

                        if (existing != null)
                        {
                            existing.Name     = row.Name;
                            if (!string.IsNullOrWhiteSpace(row.Phone))    existing.Phone    = row.Phone;
                            if (!string.IsNullOrWhiteSpace(row.Email))    existing.Email    = row.Email;
                            if (!string.IsNullOrWhiteSpace(row.Location)) existing.Location = row.Location;
                            if (row.Balance != 0)                         existing.Balance  = row.Balance;
                            result.Updated++;
                        }
                    }
                    else
                    {
                        // ── INSERT ───────────────────────────────────────────
                        insertBatch.Add(new Customer
                        {
                            Id       = Guid.NewGuid(),
                            Name     = row.Name,
                            Code     = code,
                            Phone    = row.Phone,
                            Email    = row.Email,
                            Location = row.Location,
                            Balance  = row.Balance,
                            IsActive = true
                        });

                        existingCodes.Add(code.ToLower()); // prevent intra-file duplicates
                        result.Inserted++;

                        if (insertBatch.Count >= BatchSize)
                            await FlushAsync(insertBatch, ct);
                    }
                }
                catch (Exception ex)
                {
                    result.AddError($"Customer '{row.Name}' [{code}]: {ex.Message}");
                    _logger.LogWarning(ex,
                        "[QB Import] Error processing customer row: {Name}", row.Name);
                }
            }

            await FlushAsync(insertBatch, ct);
            await _db.SaveChangesAsync(ct); // flush any pending tracked updates

            _logger.LogInformation(
                "[QB Import] Customers done – inserted:{I} updated:{U} skipped:{S} errors:{E}",
                result.Inserted, result.Updated, result.Skipped, result.Errors);

            return result;
        }

        // ─────────────────────────────────────────────────────────────
        // PUBLIC: Products / Inventory Items
        // ─────────────────────────────────────────────────────────────

        public async Task<ImportResult> ImportProductsAsync(
            Stream csvStream, CancellationToken ct = default)
        {
            var result = new ImportResult { Entity = "Products" };
            List<Dictionary<string, string>> rawRows;

            try
            {
                rawRows = CsvParserHelper.ParseStream(csvStream);
            }
            catch (Exception ex)
            {
                result.AddError($"CSV parse failed: {ex.Message}");
                return result;
            }

            result.TotalRows = rawRows.Count;
            _logger.LogInformation(
                "[QB Import] Products: {Count} rows parsed from CSV.", rawRows.Count);

            var existingSkus = (await _db.Products
                .AsNoTracking()
                .Select(p => p.Sku.ToLower())
                .ToListAsync(ct))
                .ToHashSet(System.StringComparer.Ordinal);

            // Also track existing POS product SKUs (iteq.products table)
            var existingPosSkus = (await _db.POSProducts
                .AsNoTracking()
                .Select(p => p.Sku.ToLower())
                .ToListAsync(ct))
                .ToHashSet(System.StringComparer.Ordinal);

            var insertBatch    = new List<Product>();
            var insertPosBatch = new List<POSProduct>();

            // ── Pass 1: upsert products (ERP table) + POSProducts (iteq.products) ─
            foreach (var raw in rawRows)
            {
                var row = QuickBooksFieldMapper.ToInventoryRow(raw);

                if (!row.IsValid)
                {
                    result.AddSkip(row.ValidationError ?? "Invalid row");
                    continue;
                }

                try
                {
                    if (existingSkus.Contains(row.Sku.ToLower()))
                    {
                        // ── UPDATE ERP product ───────────────────────────────
                        var existing = await _db.Products
                            .FirstOrDefaultAsync(p => p.Sku.ToLower() == row.Sku.ToLower(), ct);

                        if (existing != null)
                        {
                            if (!string.IsNullOrWhiteSpace(row.Name))        existing.Name        = row.Name;
                            if (!string.IsNullOrWhiteSpace(row.Description)) existing.Description = row.Description;
                            if (!string.IsNullOrWhiteSpace(row.Category))    existing.Category    = row.Category;
                            if (!string.IsNullOrWhiteSpace(row.Brand))       existing.Brand       = row.Brand;
                            if (!string.IsNullOrWhiteSpace(row.Unit))        existing.Unit        = row.Unit;
                            if (row.CostPrice > 0) existing.CostPrice = row.CostPrice;
                            if (row.SellPrice > 0) existing.SellPrice = row.SellPrice;
                            result.Updated++;
                        }
                    }
                    else
                    {
                        // ── INSERT ERP product ───────────────────────────────
                        insertBatch.Add(new Product
                        {
                            Id          = Guid.NewGuid(),
                            Sku         = row.Sku,
                            Name        = row.Name,
                            Description = row.Description,
                            Category    = row.Category,
                            Brand       = row.Brand,
                            CostPrice   = row.CostPrice,
                            SellPrice   = row.SellPrice,
                            Unit        = row.Unit,
                            IsActive    = true
                        });

                        existingSkus.Add(row.Sku.ToLower());
                        result.Inserted++;

                        if (insertBatch.Count >= BatchSize)
                            await FlushAsync(insertBatch, ct);
                    }

                    // ── Upsert into POSProducts (iteq.products) ──────────────
                    if (existingPosSkus.Contains(row.Sku.ToLower()))
                    {
                        var existingPos = await _db.POSProducts
                            .FirstOrDefaultAsync(p => p.Sku.ToLower() == row.Sku.ToLower(), ct);
                        if (existingPos != null)
                        {
                            if (!string.IsNullOrWhiteSpace(row.Name))        existingPos.Name        = row.Name;
                            if (!string.IsNullOrWhiteSpace(row.Description)) existingPos.Description = row.Description;
                            if (row.CostPrice > 0) existingPos.CostPrice = row.CostPrice;
                            if (row.SellPrice > 0) existingPos.SellPrice = row.SellPrice;
                            if (!string.IsNullOrWhiteSpace(row.Barcode) && string.IsNullOrWhiteSpace(existingPos.Barcode))
                                existingPos.Barcode = row.Barcode;
                            existingPos.UpdatedAt = DateTime.UtcNow;
                        }
                    }
                    else
                    {
                        insertPosBatch.Add(new POSProduct
                        {
                            Sku         = row.Sku,
                            Barcode     = string.IsNullOrWhiteSpace(row.Barcode) ? null : row.Barcode,
                            Name        = row.Name,
                            Description = row.Description,
                            CostPrice   = row.CostPrice,
                            SellPrice   = row.SellPrice,
                            TaxRate     = 16m, // default VAT rate
                            IsActive    = true,
                            CreatedAt   = DateTime.UtcNow
                        });
                        existingPosSkus.Add(row.Sku.ToLower());

                        if (insertPosBatch.Count >= BatchSize)
                        {
                            _db.POSProducts.AddRange(insertPosBatch);
                            insertPosBatch.Clear();
                            await _db.SaveChangesAsync(ct);
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.AddError($"Product '{row.Sku}' / '{row.Name}': {ex.Message}");
                    _logger.LogWarning(ex,
                        "[QB Import] Error processing product row: {Sku}", row.Sku);
                }
            }

            await FlushAsync(insertBatch, ct);
            if (insertPosBatch.Count > 0)
            {
                _db.POSProducts.AddRange(insertPosBatch);
                insertPosBatch.Clear();
            }
            await _db.SaveChangesAsync(ct);

            // ── Pass 2: create opening stock entries ─────────────────
            // Only for items that have Qty On Hand > 0 and no existing QB_IMPORT entry.
            foreach (var raw in rawRows)
            {
                var row = QuickBooksFieldMapper.ToInventoryRow(raw);
                if (!row.IsValid || row.QtyOnHand <= 0) continue;

                try
                {
                    var product = await _db.Products
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Sku.ToLower() == row.Sku.ToLower(), ct);

                    if (product == null) continue;

                    var alreadyHasEntry = await _db.StockEntries
                        .AnyAsync(s => s.ProductId == product.Id
                                    && s.Reference == "QB_IMPORT", ct);

                    if (!alreadyHasEntry)
                    {
                        _db.StockEntries.Add(new StockEntry
                        {
                            Id        = Guid.NewGuid(),
                            ProductId = product.Id,
                            Quantity  = row.QtyOnHand,
                            Cost      = row.CostPrice,
                            Reference = "QB_IMPORT",
                            Date      = DateTime.UtcNow
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "[QB Import] Could not create stock entry for SKU {Sku}", row.Sku);
                }
            }

            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "[QB Import] Products done – inserted:{I} updated:{U} skipped:{S} errors:{E}",
                result.Inserted, result.Updated, result.Skipped, result.Errors);

            return result;
        }

        // ─────────────────────────────────────────────────────────────
        // PUBLIC: Vendors
        // ─────────────────────────────────────────────────────────────

        public async Task<ImportResult> ImportVendorsAsync(
            Stream csvStream, CancellationToken ct = default)
        {
            var result = new ImportResult { Entity = "Vendors" };
            List<Dictionary<string, string>> rawRows;

            try
            {
                rawRows = CsvParserHelper.ParseStream(csvStream);
            }
            catch (Exception ex)
            {
                result.AddError($"CSV parse failed: {ex.Message}");
                return result;
            }

            result.TotalRows = rawRows.Count;
            _logger.LogInformation(
                "[QB Import] Vendors: {Count} rows parsed from CSV.", rawRows.Count);

            var existingCodes = (await _db.Vendors
                .AsNoTracking()
                .Select(v => v.Code.ToLower())
                .ToListAsync(ct))
                .ToHashSet(System.StringComparer.Ordinal);

            var insertBatch = new List<Vendor>();

            foreach (var raw in rawRows)
            {
                var row = QuickBooksFieldMapper.ToVendorRow(raw);

                if (!row.IsValid)
                {
                    result.AddSkip(row.ValidationError ?? "Invalid row");
                    continue;
                }

                var code = string.IsNullOrWhiteSpace(row.Code)
                    ? Slugify(row.Name) : row.Code;

                try
                {
                    if (existingCodes.Contains(code.ToLower()))
                    {
                        // ── UPDATE ──────────────────────────────────────────
                        var existing = await _db.Vendors
                            .FirstOrDefaultAsync(v => v.Code.ToLower() == code.ToLower(), ct);

                        if (existing != null)
                        {
                            if (!string.IsNullOrWhiteSpace(row.Name))          existing.Name          = row.Name;
                            if (!string.IsNullOrWhiteSpace(row.ContactPerson)) existing.ContactPerson = row.ContactPerson;
                            if (!string.IsNullOrWhiteSpace(row.Phone))         existing.Phone         = row.Phone;
                            if (!string.IsNullOrWhiteSpace(row.Email))         existing.Email         = row.Email;
                            if (!string.IsNullOrWhiteSpace(row.Location))      existing.Location      = row.Location;
                            result.Updated++;
                        }
                    }
                    else
                    {
                        // ── INSERT ───────────────────────────────────────────
                        insertBatch.Add(new Vendor
                        {
                            Id            = Guid.NewGuid(),
                            Name          = row.Name,
                            ContactPerson = row.ContactPerson,
                            Code          = code,
                            Phone         = row.Phone,
                            Email         = row.Email,
                            Location      = row.Location,
                            IsActive      = true
                        });

                        existingCodes.Add(code.ToLower());
                        result.Inserted++;

                        if (insertBatch.Count >= BatchSize)
                            await FlushAsync(insertBatch, ct);
                    }
                }
                catch (Exception ex)
                {
                    result.AddError($"Vendor '{row.Name}' [{code}]: {ex.Message}");
                    _logger.LogWarning(ex,
                        "[QB Import] Error processing vendor row: {Name}", row.Name);
                }
            }

            await FlushAsync(insertBatch, ct);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "[QB Import] Vendors done – inserted:{I} updated:{U} skipped:{S} errors:{E}",
                result.Inserted, result.Updated, result.Skipped, result.Errors);

            return result;
        }

        // ─────────────────────────────────────────────────────────────
        // PUBLIC: Dry-run variants (NO database writes)
        // ─────────────────────────────────────────────────────────────

        public async Task<DryRunImportResult> DryRunCustomersAsync(
            Stream csvStream, CancellationToken ct = default)
        {
            var result = new DryRunImportResult { Entity = "Customers" };
            List<Dictionary<string, string>> rawRows;
            try { rawRows = CsvParserHelper.ParseStream(csvStream); }
            catch (Exception ex) { result.AddError($"CSV parse failed: {ex.Message}"); return result; }

            result.TotalRows = rawRows.Count;
            var existingCodes = (await _db.Customers.AsNoTracking()
                .Select(c => c.Code.ToLower()).ToListAsync(ct))
                .ToHashSet(StringComparer.Ordinal);
            var seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var raw in rawRows)
            {
                var row = QuickBooksFieldMapper.ToCustomerRow(raw);
                if (!row.IsValid) { result.AddSkip(row.ValidationError ?? "Invalid row"); continue; }
                var code = string.IsNullOrWhiteSpace(row.Code) ? Slugify(row.Name) : row.Code;
                if (!seenInFile.Add(code)) { result.AddSkip($"Duplicate in file: {row.Name} [{code}]"); continue; }
                if (existingCodes.Contains(code.ToLower()))
                { result.Updated++;  result.AddSampleUpdate($"UPDATE  {row.Name} [{code}] phone={row.Phone} loc={row.Location}"); }
                else
                { result.Inserted++; result.AddSampleInsert($"INSERT  {row.Name} [{code}] phone={row.Phone} loc={row.Location}"); }
            }
            return result;
        }

        public async Task<DryRunImportResult> DryRunProductsAsync(
            Stream csvStream, CancellationToken ct = default)
        {
            var result = new DryRunImportResult { Entity = "Products" };
            List<Dictionary<string, string>> rawRows;
            try { rawRows = CsvParserHelper.ParseStream(csvStream); }
            catch (Exception ex) { result.AddError($"CSV parse failed: {ex.Message}"); return result; }

            result.TotalRows = rawRows.Count;
            var existingSkus = (await _db.Products.AsNoTracking()
                .Select(p => p.Sku.ToLower()).ToListAsync(ct))
                .ToHashSet(StringComparer.Ordinal);
            var seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var raw in rawRows)
            {
                var row = QuickBooksFieldMapper.ToInventoryRow(raw);
                if (!row.IsValid) { result.AddSkip(row.ValidationError ?? "Invalid row"); continue; }
                if (!seenInFile.Add(row.Sku)) { result.AddSkip($"Duplicate SKU in file: {row.Sku}"); continue; }
                if (existingSkus.Contains(row.Sku.ToLower()))
                { result.Updated++;  result.AddSampleUpdate($"UPDATE  [{row.Sku}] {row.Name} cat={row.Category} cost={row.CostPrice} price={row.SellPrice}"); }
                else
                {
                    result.Inserted++; result.AddSampleInsert($"INSERT  [{row.Sku}] {row.Name} cat={row.Category} vendor={row.Brand} cost={row.CostPrice} price={row.SellPrice} qty={row.QtyOnHand}");
                    if (row.QtyOnHand > 0) result.StockEntriesWouldCreate++;
                }
            }
            return result;
        }

        public async Task<DryRunImportResult> DryRunVendorsAsync(
            Stream csvStream, CancellationToken ct = default)
        {
            var result = new DryRunImportResult { Entity = "Vendors" };
            List<Dictionary<string, string>> rawRows;
            try { rawRows = CsvParserHelper.ParseStream(csvStream); }
            catch (Exception ex) { result.AddError($"CSV parse failed: {ex.Message}"); return result; }

            result.TotalRows = rawRows.Count;
            var existingCodes = (await _db.Vendors.AsNoTracking()
                .Select(v => v.Code.ToLower()).ToListAsync(ct))
                .ToHashSet(StringComparer.Ordinal);
            var seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var raw in rawRows)
            {
                var row = QuickBooksFieldMapper.ToVendorRow(raw);
                if (!row.IsValid) { result.AddSkip(row.ValidationError ?? "Invalid row"); continue; }
                var code = string.IsNullOrWhiteSpace(row.Code) ? Slugify(row.Name) : row.Code;
                if (!seenInFile.Add(code)) { result.AddSkip($"Duplicate in file: {row.Name} [{code}]"); continue; }
                if (existingCodes.Contains(code.ToLower()))
                { result.Updated++;  result.AddSampleUpdate($"UPDATE  {row.Name} [{code}]"); }
                else
                { result.Inserted++; result.AddSampleInsert($"INSERT  {row.Name} [{code}] phone={row.Phone}"); }
            }
            return result;
        }

        // ─────────────────────────────────────────────────────────────
        // Private helpers
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Adds the batch to the DbContext and saves, then clears the batch list.
        /// The change tracker is cleared after each flush to keep memory bounded.
        /// </summary>
        private async Task FlushAsync<T>(List<T> batch, CancellationToken ct) where T : class
        {
            if (batch.Count == 0) return;
            _db.Set<T>().AddRange(batch);
            await _db.SaveChangesAsync(ct);
            _db.ChangeTracker.Clear(); // important: prevents memory build-up on large imports
            batch.Clear();
        }

        /// <summary>
        /// Converts a name to an uppercase code slug (e.g. "John Smith" → "JOHN-SMITH").
        /// Capped at 30 characters to fit the Code column.
        /// </summary>
        private static string Slugify(string name, int max = 30)
        {
            var slug = Regex.Replace(name.ToUpperInvariant(), @"[^A-Z0-9]", "-");
            slug = Regex.Replace(slug, @"-{2,}", "-").Trim('-');
            return slug.Length > max ? slug.Substring(0, max).TrimEnd('-') : slug;
        }
    }
}
