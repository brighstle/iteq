using System.Threading;
using System.Threading.Tasks;
using ITEQ.Server.Infrastructure.DTOs.Imports;
using ITEQ.Server.Infrastructure.Services.Imports;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
// Alias avoids ambiguity with ControllerBase.File() inherited method
using IoFile = System.IO.File;

namespace ITEQ.Server.API.Controllers
{
    /// <summary>
    /// Import QuickBooks POS V8 exported CSV files into ITEQ tables.
    ///
    /// Workflow:
    ///   1. Export from QuickBooks POS: Customers, Inventory Items, Vendors.
    ///   2. POST the CSV file to the relevant endpoint below.
    ///   3. Review the returned ImportResult for inserted / updated / skipped / error counts.
    ///
    /// Tip: Use POST /api/imports/quickbooks/all to import all three files at once.
    /// </summary>
    [ApiController]
    [Route("api/imports/quickbooks")]
    public class ImportsController : ControllerBase
    {
        private readonly QuickBooksImportService _svc;

        public ImportsController(QuickBooksImportService svc) => _svc = svc;

        // ─────────────────────────────────────────────────────────────
        // POST /api/imports/quickbooks/customers
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Import a QuickBooks Customers Export CSV file.
        /// Accepts any QuickBooks POS V8 / Multi-store customer export.
        /// New customers are inserted; existing ones (matched by Account No) are updated.
        /// </summary>
        /// <param name="file">
        ///   The .csv file uploaded via multipart/form-data. 
        ///   Form field name must be <c>file</c>.
        /// </param>
        [HttpPost("customers")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ImportResult), 200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ImportCustomers(
            [FromForm] IFormFile file,
            CancellationToken ct)
        {
            var err = ValidateFile(file, "Customers Export");
            if (err != null) return BadRequest(new { error = err });

            await using var stream = file.OpenReadStream();
            return Ok(await _svc.ImportCustomersAsync(stream, ct));
        }

        // ─────────────────────────────────────────────────────────────
        // POST /api/imports/quickbooks/products
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Import a QuickBooks Inventory Items Export CSV file.
        /// Products are upserted by SKU (Item Number).
        /// Opening StockEntry records are created for items with Qty On Hand > 0
        /// (only once per product – idempotent).
        /// </summary>
        [HttpPost("products")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ImportResult), 200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ImportProducts(
            [FromForm] IFormFile file,
            CancellationToken ct)
        {
            var err = ValidateFile(file, "Inventory Items Export");
            if (err != null) return BadRequest(new { error = err });

            await using var stream = file.OpenReadStream();
            return Ok(await _svc.ImportProductsAsync(stream, ct));
        }

        // ─────────────────────────────────────────────────────────────
        // POST /api/imports/quickbooks/vendors
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Import a QuickBooks Vendors Export CSV file.
        /// Vendors are upserted by Account No (auto-generated from name if absent).
        /// </summary>
        [HttpPost("vendors")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ImportResult), 200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ImportVendors(
            [FromForm] IFormFile file,
            CancellationToken ct)
        {
            var err = ValidateFile(file, "Vendors Export");
            if (err != null) return BadRequest(new { error = err });

            await using var stream = file.OpenReadStream();
            return Ok(await _svc.ImportVendorsAsync(stream, ct));
        }

        // ─────────────────────────────────────────────────────────────
        // POST /api/imports/quickbooks/all
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Import all three QuickBooks export files in a single request.
        /// All three file parameters are optional — omit any file you don't need.
        /// Import order: Vendors → Products → Customers (prevents broken brand references).
        /// </summary>
        /// <param name="vendorsFile">QuickBooks Vendors Export .csv (form field: <c>vendorsFile</c>).</param>
        /// <param name="productsFile">QuickBooks Inventory Items Export .csv (form field: <c>productsFile</c>).</param>
        /// <param name="customersFile">QuickBooks Customers Export .csv (form field: <c>customersFile</c>).</param>
        [HttpPost("all")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(AllImportResult), 200)]
        public async Task<IActionResult> ImportAll(
            [FromForm] IFormFile? vendorsFile,
            [FromForm] IFormFile? productsFile,
            [FromForm] IFormFile? customersFile,
            CancellationToken ct)
        {
            var result = new AllImportResult();

            // ① Vendors first – products may reference vendor/brand names
            if (vendorsFile is { Length: > 0 })
            {
                await using var s = vendorsFile.OpenReadStream();
                result.Vendors = await _svc.ImportVendorsAsync(s, ct);
            }

            // ② Products next
            if (productsFile is { Length: > 0 })
            {
                await using var s = productsFile.OpenReadStream();
                result.Products = await _svc.ImportProductsAsync(s, ct);
            }

            // ③ Customers last
            if (customersFile is { Length: > 0 })
            {
                await using var s = customersFile.OpenReadStream();
                result.Customers = await _svc.ImportCustomersAsync(s, ct);
            }

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────
        // POST /api/imports/quickbooks/dry-run/all
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Dry-run: parse and validate all three files with NO database writes.
        /// Returns exactly what a real import would insert / update / skip / error.
        /// All three file parameters are optional — omit any you don't need.
        /// </summary>
        [HttpPost("dry-run/all")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(AllDryRunResult), 200)]
        public async Task<IActionResult> DryRunAll(
            [FromForm] IFormFile? vendorsFile,
            [FromForm] IFormFile? productsFile,
            [FromForm] IFormFile? customersFile,
            CancellationToken ct)
        {
            var result = new AllDryRunResult();

            if (vendorsFile is { Length: > 0 })
            {
                await using var s = vendorsFile.OpenReadStream();
                result.Vendors = await _svc.DryRunVendorsAsync(s, ct);
            }
            if (productsFile is { Length: > 0 })
            {
                await using var s = productsFile.OpenReadStream();
                result.Products = await _svc.DryRunProductsAsync(s, ct);
            }
            if (customersFile is { Length: > 0 })
            {
                await using var s = customersFile.OpenReadStream();
                result.Customers = await _svc.DryRunCustomersAsync(s, ct);
            }

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────
        // POST /api/imports/quickbooks/from-disk
        // Trigger import from server-side files (no HTTP file upload needed)
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Import all three QuickBooks CSV files from the server's documents folder.
        /// Add ?dryRun=true to preview without writing to the database.
        /// Import order: Vendors → Products → Customers.
        /// </summary>
        [HttpPost("from-disk")]
        [ProducesResponseType(typeof(AllImportResult), 200)]
        [ProducesResponseType(typeof(AllDryRunResult), 200)]
        public async Task<IActionResult> ImportFromDisk(
            [FromQuery] string? folder,
            [FromQuery] bool dryRun = false,
            CancellationToken ct = default)
        {
            var dir = folder
                ?? @"E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\src\ITEQ.ERP\documents";

            if (!Directory.Exists(dir))
                return BadRequest(new { error = $"Folder not found: {dir}" });

            var vendorPath   = Path.Combine(dir, "Vendors Export.csv");
            var productsPath = Path.Combine(dir, "Inventory Items Export.csv");
            var custPath     = Path.Combine(dir, "Customers Export.csv");

            if (dryRun)
            {
                var dry = new AllDryRunResult();
                if (IoFile.Exists(vendorPath))
                { await using var s = IoFile.OpenRead(vendorPath);   dry.Vendors   = await _svc.DryRunVendorsAsync(s, ct); }
                if (IoFile.Exists(productsPath))
                { await using var s = IoFile.OpenRead(productsPath); dry.Products  = await _svc.DryRunProductsAsync(s, ct); }
                if (IoFile.Exists(custPath))
                { await using var s = IoFile.OpenRead(custPath);     dry.Customers = await _svc.DryRunCustomersAsync(s, ct); }
                return Ok(dry);
            }

            var real = new AllImportResult();
            if (IoFile.Exists(vendorPath))
            { await using var s = IoFile.OpenRead(vendorPath);   real.Vendors   = await _svc.ImportVendorsAsync(s, ct); }
            if (IoFile.Exists(productsPath))
            { await using var s = IoFile.OpenRead(productsPath); real.Products  = await _svc.ImportProductsAsync(s, ct); }
            if (IoFile.Exists(custPath))
            { await using var s = IoFile.OpenRead(custPath);     real.Customers = await _svc.ImportCustomersAsync(s, ct); }
            return Ok(real);
        }

        // ─────────────────────────────────────────────────────────────
        // Helper
        // ─────────────────────────────────────────────────────────────

        private static string? ValidateFile(IFormFile? file, string friendlyName)
        {
            if (file == null || file.Length == 0)
                return $"No file uploaded. Expected a QuickBooks {friendlyName} .csv file.";

            if (!file.FileName.EndsWith(".csv", System.StringComparison.OrdinalIgnoreCase))
                return "File must be a .csv file.";

            return null;
        }
    }
}
