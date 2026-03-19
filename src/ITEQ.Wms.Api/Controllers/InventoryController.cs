using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Infrastructure.Services;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/inventory")]
    [Authorize]
    public class InventoryController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly InventoryService _inventoryService;
        private readonly BarcodeService _barcodeService;
        private readonly ILogger<InventoryController> _logger;

        public InventoryController(WmsDbContext db, InventoryService inventoryService, BarcodeService barcodeService, ILogger<InventoryController> logger)
        {
            _db = db;
            _inventoryService = inventoryService;
            _barcodeService = barcodeService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetInventory() =>
            Ok(await _db.Inventories.AsNoTracking().ToListAsync());

        [HttpGet("bins")]
        public async Task<IActionResult> GetBins() =>
            Ok(await _db.Bins.AsNoTracking().ToListAsync());

        [HttpGet("serials")]
        public async Task<IActionResult> GetSerials() =>
            Ok(await _db.SerialNumbers.AsNoTracking().ToListAsync());

        [HttpGet("lots")]
        public async Task<IActionResult> GetLots() =>
            Ok(await _db.LotNumbers.AsNoTracking().ToListAsync());

        [HttpGet("fifo/{productId}")]
        public async Task<IActionResult> GetFIFO(Guid productId)
        {
            var txns = await _db.InventoryTransactions
                .Where(t => t.ProductId == productId)
                .OrderBy(t => t.Timestamp)
                .AsNoTracking()
                .ToListAsync();
            return Ok(txns);
        }

        /// <summary>
        /// Get inventory balances
        /// </summary>
        [HttpGet("balances")]
        public async Task<ActionResult<List<object>>> GetBalances()
        {
            var balances = await _db.InventoryBalances.AsNoTracking().ToListAsync();
            return Ok(balances);
        }

        /// <summary>
        /// Get stock ledger entries
        /// </summary>
        [HttpGet("stock-ledger")]
        public async Task<ActionResult<List<object>>> GetStockLedger([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var query = _db.WmsStockLedger.AsNoTracking().AsQueryable();
            if (dateFrom.HasValue) query = query.Where(m => m.PostedAt >= dateFrom.Value);
            if (dateTo.HasValue) query = query.Where(m => m.PostedAt <= dateTo.Value);
            var ledgers = await query.ToListAsync();
            return Ok(ledgers);
        }

        /// <summary>
        /// Get inventory transactions
        /// </summary>
        [HttpGet("transactions")]
        public async Task<ActionResult<List<object>>> GetTransactions([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var query = _db.InventoryTransactions.AsNoTracking().AsQueryable();
            if (dateFrom.HasValue) query = query.Where(m => m.Timestamp >= dateFrom.Value);
            if (dateTo.HasValue) query = query.Where(m => m.Timestamp <= dateTo.Value);
            var txns = await query.ToListAsync();
            return Ok(txns);
        }

        /// <summary>
        /// Issues (deducts) stock from WMS inventory (stock out for sales, etc.)
        /// </summary>
        [HttpPost("issue-stock")]
        public async Task<IActionResult> IssueStock([FromBody] IssueStockRequest req)
        {
            if (req == null || req.WarehouseId == Guid.Empty || req.BinId == Guid.Empty || req.ProductId == Guid.Empty || req.Qty <= 0)
                return BadRequest("Invalid request");
            try
            {
                await _inventoryService.IssueStockAsync(
                    req.WarehouseId,
                    req.BinId,
                    req.ProductId,
                    req.Qty,
                    req.Reference ?? "SALE",
                    req.PostedBy ?? "system",
                    req.LotNo,
                    req.SerialNo
                );
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get stock levels report using inventory balances
        /// </summary>
        [HttpGet("stocklevels")]
        public async Task<ActionResult<List<object>>> GetStockLevels()
        {
            try
            {
                var stockLevels = await _db.InventoryBalances
                    .AsNoTracking()
                    .Select(b => new
                    {
                        ProductId = b.ProductId,
                        WarehouseId = b.WarehouseId,
                        BinId = b.BinId,
                        QuantityOnHand = b.QtyOnHand,
                        QuantityReserved = b.QtyReserved,
                        QuantityAvailable = b.QtyAvailable,
                        Status = b.QtyAvailable > 0 ? "In Stock" : "Out of Stock"
                    })
                    .OrderByDescending(x => x.QuantityOnHand)
                    .ToListAsync();
                return Ok(stockLevels.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get inventory movement/transaction history
        /// </summary>
        [HttpGet("movement")]
        public async Task<ActionResult<List<object>>> GetMovement([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.InventoryTransactions.AsNoTracking().AsQueryable();
                if (dateFrom.HasValue) query = query.Where(t => t.Timestamp >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(t => t.Timestamp <= dateTo.Value);

                var movements = await query
                    .OrderByDescending(t => t.Timestamp)
                    .Select(t => new
                    {
                        TransactionId = t.Id,
                        ProductId = t.ProductId,
                        TransactionType = t.TransactionType,
                        Quantity = t.Quantity,
                        Timestamp = t.Timestamp
                    })
                    .ToListAsync();
                return Ok(movements.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get low/out of stock items from stock ledger
        /// </summary>
        [HttpGet("lowstock")]
        public async Task<ActionResult<List<object>>> GetLowStock()
        {
            try
            {
                var lowStockItems = await _db.WmsStockLedger
                    .AsNoTracking()
                    .GroupBy(l => l.ProductId)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        WarehouseId = g.First().WarehouseId,
                        TotalQtyIn = g.Where(l => l.QtyIn > 0).Sum(l => l.QtyIn),
                        TotalQtyOut = g.Where(l => l.QtyOut > 0).Sum(l => l.QtyOut),
                        Balance = g.Sum(l => l.Balance),
                        Status = g.Sum(l => l.Balance) == 0 ? "Out of Stock" : "Low Stock"
                    })
                    .Where(x => x.Balance == 0 || x.Balance < 10)
                    .OrderBy(x => x.Balance)
                    .ToListAsync();
                return Ok(lowStockItems.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get goods receipt/dispatch history from stock ledger
        /// </summary>
        [HttpGet("goodshistory")]
        public async Task<ActionResult<List<object>>> GetGoodsHistory([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.WmsStockLedger.AsNoTracking().AsQueryable();
                if (dateFrom.HasValue) query = query.Where(l => l.PostedAt >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(l => l.PostedAt <= dateTo.Value);

                var history = await query
                    .OrderByDescending(l => l.PostedAt)
                    .Select(l => new
                    {
                        LedgerId = l.Id,
                        ProductId = l.ProductId,
                        WarehouseId = l.WarehouseId,
                        BinId = l.BinId,
                        QtyIn = l.QtyIn,
                        QtyOut = l.QtyOut,
                        TransactionType = l.QtyIn > 0 ? "Goods Receipt" : "Goods Dispatch",
                        Reference = l.Reference,
                        PostedAt = l.PostedAt
                    })
                    .ToListAsync();
                return Ok(history.Cast<object>().ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("scan-history")]
        public async Task<IActionResult> GetScanHistory(
            [FromQuery] string? userId,
            [FromQuery] DateTime? dateFrom,
            [FromQuery] DateTime? dateTo,
            [FromQuery] int limit = 50)
        {
            try
            {
                var query = _db.AuditLogs.Where(a => a.EntityType == "BARCODE_SCAN").AsQueryable();
                if (!string.IsNullOrEmpty(userId))  query = query.Where(a => a.PerformedBy == userId);
                if (dateFrom.HasValue)              query = query.Where(a => a.PerformedAt >= dateFrom);
                if (dateTo.HasValue)                query = query.Where(a => a.PerformedAt <= dateTo);

                var history = await query
                    .OrderByDescending(a => a.PerformedAt)
                    .Take(Math.Min(limit, 200))
                    .Select(a => new {
                        ScanId      = a.Id,
                        Operation   = a.NewValue,
                        Result      = a.Action,
                        PerformedBy = a.PerformedBy,
                        PerformedAt = a.PerformedAt
                    })
                    .ToListAsync();

                return Ok(new { count = history.Count, scans = history });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching scan history");
                return StatusCode(500, new { error = "Failed to fetch scan history", details = ex.Message });
            }
        }

        // ── BARCODE VALIDATION (Phase 2C) ──────────────────────────────────
        /// <summary>
        /// Validate a product barcode and return product details
        /// Used during receiving workflow to scan items
        /// </summary>
        [HttpPost("validate-barcode")]
        public async Task<IActionResult> ValidateBarcode([FromBody] BarcodeValidationRequest req)
        {
            if (string.IsNullOrEmpty(req?.Barcode))
                return BadRequest(new { error = "Barcode is required" });

            try
            {
                var result = await _barcodeService.ValidateProductBarcodeAsync(req.Barcode);

                // Log the scan attempt
                var userId = User.Identity?.Name ?? "system";
                _ = _barcodeService.LogScanAsync(req.Barcode, "INVENTORY_RECEIVE", result.IsValid, userId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating barcode");
                return StatusCode(500, new { error = "Failed to validate barcode", details = ex.Message });
            }
        }

        /// <summary>
        /// Validate a serial number against an inventory record
        /// </summary>
        [HttpPost("validate-serial")]
        public async Task<IActionResult> ValidateSerial([FromBody] SerialValidationRequest req)
        {
            if (string.IsNullOrEmpty(req?.SerialNo) || req.InventoryId == Guid.Empty)
                return BadRequest(new { error = "SerialNo and InventoryId are required" });

            try
            {
                var result = await _barcodeService.ValidateSerialNumberAsync(req.SerialNo, req.InventoryId);

                var userId = User.Identity?.Name ?? "system";
                _ = _barcodeService.LogScanAsync(req.SerialNo, "VALIDATE_SERIAL", result.IsValid, userId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating serial");
                return StatusCode(500, new { error = "Failed to validate serial", details = ex.Message });
            }
        }

        /// <summary>
        /// Validate a lot number against an inventory record
        /// </summary>
        [HttpPost("validate-lot")]
        public async Task<IActionResult> ValidateLot([FromBody] LotValidationRequest req)
        {
            if (string.IsNullOrEmpty(req?.LotNo) || req.InventoryId == Guid.Empty)
                return BadRequest(new { error = "LotNo and InventoryId are required" });

            try
            {
                var result = await _barcodeService.ValidateLotNumberAsync(req.LotNo, req.InventoryId);

                var userId = User.Identity?.Name ?? "system";
                _ = _barcodeService.LogScanAsync(req.LotNo, "VALIDATE_LOT", result.IsValid, userId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating lot");
                return StatusCode(500, new { error = "Failed to validate lot", details = ex.Message });
            }
        }

        /// <summary>
        /// Receive stock using validated barcodes (from purchase receipt line)
        /// Validates product barcode before receiving into bin
        /// </summary>
        [HttpPost("receive-with-barcode")]
        public async Task<IActionResult> ReceiveWithBarcode([FromBody] ReceiveWithBarcodeRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.Barcode) || req.WarehouseId == Guid.Empty ||
                req.BinId == Guid.Empty || req.Qty <= 0)
                return BadRequest(new { error = "Barcode, WarehouseId, BinId, and Qty are required" });

            try
            {
                // Step 1: Validate barcode
                var barcodeValidation = await _barcodeService.ValidateProductBarcodeAsync(req.Barcode);
                if (!barcodeValidation.IsValid)
                    return BadRequest(new { error = barcodeValidation.Error });

                var productId = barcodeValidation.ProductId.Value;

                // Step 2: Validate bin exists
                var bin = await _db.Bins.FindAsync(req.BinId);
                if (bin == null)
                    return BadRequest(new { error = $"Bin {req.BinId} not found" });

                // Step 3: Receive stock
                var userId = User.Identity?.Name ?? "system";
                await _inventoryService.ReceiveStockAsync(
                    req.WarehouseId,
                    req.BinId,
                    productId,
                    req.Qty,
                    req.UnitCost ?? 0,
                    req.Reference ?? $"BARCODE:{req.Barcode}",
                    userId,
                    req.LotNo,
                    req.SerialNo
                );

                // Step 4: Log successful scan
                _ = _barcodeService.LogScanAsync(req.Barcode, "INVENTORY_RECEIVE", true, userId,
                    $"Received {req.Qty} units into bin {bin.Code}");

                _logger.LogInformation("Stock received via barcode: {Barcode} Qty={Qty} Bin={BinCode}",
                    req.Barcode, req.Qty, bin.Code);

                return Ok(new
                {
                    message = "Stock received successfully",
                    product = new { productId, name = barcodeValidation.ProductName, sku = barcodeValidation.Sku },
                    bin = new { binId = bin.Id, code = bin.Code },
                    quantity = req.Qty
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error receiving stock with barcode");
                return StatusCode(500, new { error = "Failed to receive stock", details = ex.Message });
            }
        }

        public class IssueStockRequest
        {
            public Guid WarehouseId { get; set; }
            public Guid BinId { get; set; }
            public Guid ProductId { get; set; }
            public decimal Qty { get; set; }
            public string? Reference { get; set; }
            public string? PostedBy { get; set; }
            public string? LotNo { get; set; }
            public string? SerialNo { get; set; }
        }

        public class BarcodeValidationRequest
        {
            public string Barcode { get; set; } = string.Empty;
        }

        public class SerialValidationRequest
        {
            public string SerialNo { get; set; } = string.Empty;
            public Guid InventoryId { get; set; }
        }

        public class LotValidationRequest
        {
            public string LotNo { get; set; } = string.Empty;
            public Guid InventoryId { get; set; }
        }

        public class ReceiveWithBarcodeRequest
        {
            public string Barcode { get; set; } = string.Empty;
            public Guid WarehouseId { get; set; }
            public Guid BinId { get; set; }
            public decimal Qty { get; set; }
            public decimal? UnitCost { get; set; }
            public string? Reference { get; set; }
            public string? LotNo { get; set; }
            public string? SerialNo { get; set; }
        }
    }
}
