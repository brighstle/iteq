using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Infrastructure.Services;
using ITEQ.Server.Infrastructure.Persistence;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/inventory")]
    [Authorize]
    public class InventoryController : ControllerBase
    {
        private readonly InventoryService _inventory;
        private readonly InventoryAdjustmentService _adjustment;
        private readonly ITEQDbContext _db;
        private readonly SyncService _syncService;

        public InventoryController(InventoryService inventory, InventoryAdjustmentService adjustment, ITEQDbContext db, SyncService syncService)
        {
            _inventory = inventory;
            _adjustment = adjustment;
            _db = db;
            _syncService = syncService;
        }

        [HttpGet("products")]
        public async Task<List<ProductDto>> GetProducts()
        {
            var products = await _inventory.GetAllProductsAsync();
            var result = new List<ProductDto>();
            foreach (var p in products)
            {
                var qty = await _inventory.GetStockOnHandAsync(p.Id);
                result.Add(new ProductDto
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Barcode = p.Barcode,
                    Name = p.Name,
                    Category = p.Category,
                    CostPrice = p.CostPrice,
                    SellPrice = p.SellPrice,
                    QtyOnHand = qty
                });
            }
            return result;
        }

        /// <summary>
        /// Fast barcode lookup for ERP/WMS products — GET /api/inventory/products/barcode/{code}
        /// </summary>
        [HttpGet("products/barcode/{code}")]
        public async Task<ActionResult<ProductDto>> GetProductByBarcode(string code)
        {
            var products = await _inventory.GetAllProductsAsync();
            var match = products.FirstOrDefault(p =>
                !string.IsNullOrEmpty(p.Barcode) &&
                p.Barcode.Equals(code, StringComparison.OrdinalIgnoreCase) &&
                p.IsActive);

            if (match == null)
                return NotFound(new { error = $"No active ERP product with barcode '{code}'" });

            var qty = await _inventory.GetStockOnHandAsync(match.Id);
            return Ok(new ProductDto
            {
                Id = match.Id,
                Sku = match.Sku,
                Barcode = match.Barcode,
                Name = match.Name,
                Category = match.Category,
                CostPrice = match.CostPrice,
                SellPrice = match.SellPrice,
                QtyOnHand = qty
            });
        }

        [HttpPost("products")]
        public async Task<Guid> AddProduct(Product product) => await _inventory.AddProductAsync(product);

        [HttpDelete("products/{id}")]
        public async Task<ActionResult> DeleteProduct(Guid id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound(new { error = "Product not found" });

            product.IsActive = false;
            _db.Products.Update(product);
            await _db.SaveChangesAsync();

            return Ok(new { message = $"Product '{product.Name}' has been deactivated" });
        }

        [HttpGet("stock/{productId}")]
        public async Task<int> GetStock(Guid productId) => await _inventory.GetStockOnHandAsync(productId);

        [HttpGet("fifo/{productId}")]
        public async Task<List<StockEntry>> GetFifoLayers(Guid productId) => await _inventory.GetFifoLayersAsync(productId);

        [HttpPost("stockin")]
        public async Task<Guid> ReceiveStock([FromBody] StockEntry entry)
        {
            var result = await _inventory.ReceiveStockAsync(entry.ProductId, entry.Quantity, entry.Cost, entry.Reference);

            // Sync stock receipt to POS inventory (async, non-blocking)
            _ = _syncService.SyncStockinToPosAsync(entry.ProductId, (int)entry.Quantity, entry.Reference ?? "GRN");

            return result;
        }

        [HttpPost("adjust")]
        public async Task<Guid> AdjustStock([FromBody] InventoryAdjustmentRequest req) =>
            await _adjustment.AdjustStockAsync(req.ProductId, req.QtyDelta, req.Reason, req.WarehouseId, req.AdjustedBy);

        [HttpGet("reorder-levels")]
        public async Task<List<ReorderLevelDto>> GetReorderLevels()
        {
            var products = await _inventory.GetAllProductsAsync();
            var result = new List<ReorderLevelDto>();
            foreach (var p in products)
            {
                var qty = await _inventory.GetStockOnHandAsync(p.Id);
                result.Add(new ReorderLevelDto
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Category = p.Category,
                    CurrentStock = qty,
                    ReorderLevel = 10, // Default reorder level
                    AlertStatus = qty <= 10 ? "Low" : "Normal"
                });
            }
            return result;
        }

        [HttpGet("ledger")]
        public async Task<ActionResult<List<StockLedgerDto>>> GetLedger(Guid? productId = null, Guid? warehouseId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _db.StockLedgers.AsQueryable();

            if (productId.HasValue)
                query = query.Where(l => l.ProductId == productId);

            if (warehouseId.HasValue)
                query = query.Where(l => l.WarehouseId == warehouseId);

            if (fromDate.HasValue)
                query = query.Where(l => l.Date >= fromDate);

            if (toDate.HasValue)
                query = query.Where(l => l.Date <= toDate);

            var ledgerEntries = await query.OrderByDescending(l => l.Date).ToListAsync();

            return Ok(ledgerEntries.Select(l => new StockLedgerDto
            {
                Id = l.Id,
                ProductId = l.ProductId,
                WarehouseId = l.WarehouseId,
                Date = l.Date,
                QtyIn = l.QtyIn,
                QtyOut = l.QtyOut,
                Balance = l.Balance
            }).ToList());
        }

        [HttpGet("ledger/{productId}")]
        public async Task<ActionResult<List<StockLedgerDto>>> GetLedgerByProduct(Guid productId)
        {
            return await GetLedger(productId);
        }

        [HttpGet("ledger/warehouse/{warehouseId}")]
        public async Task<ActionResult<List<StockLedgerDto>>> GetLedgerByWarehouse(Guid warehouseId)
        {
            return await GetLedger(warehouseId: warehouseId);
        }

        [HttpGet("adjustments")]
        public async Task<ActionResult<List<AdjustmentDto>>> GetAdjustments()
        {
            var products = await _db.Products.AsNoTracking().ToListAsync();
            var warehouses = await _db.Warehouses.AsNoTracking().ToListAsync();
            var ledger = await _db.StockLedgers
                .AsNoTracking()
                .OrderByDescending(l => l.Date)
                .ToListAsync();

            var result = ledger.Select(l =>
            {
                var product = products.FirstOrDefault(p => p.Id == l.ProductId);
                var warehouse = warehouses.FirstOrDefault(w => w.Id == l.WarehouseId);
                var adjType = l.QtyIn > 0 ? "Stock In" : "Stock Out";
                return new AdjustmentDto
                {
                    Id = l.Id,
                    AdjNo = l.Id.ToString().Substring(0, 8).ToUpper(),
                    Date = l.Date,
                    ItemSku = product?.Sku ?? "",
                    ItemName = product?.Name ?? "",
                    Warehouse = warehouse?.Name ?? "Default",
                    Reason = !string.IsNullOrEmpty(l.Reference) ? l.Reference : adjType,
                    QtyAdjusted = l.QtyIn > 0 ? l.QtyIn : -l.QtyOut,
                    AdjustedBy = l.CreatedBy ?? "System",
                    Status = "Posted"
                };
            }).ToList();

            return Ok(result);
        }

        [HttpGet("transfers")]
        public async Task<ActionResult<List<TransferDto>>> GetTransfers()
        {
            var transfers = await _db.StockTransfers.AsNoTracking().ToListAsync();
            var products = await _db.Products.AsNoTracking().ToListAsync();
            var warehouses = await _db.Warehouses.AsNoTracking().ToListAsync();

            return Ok(transfers.Select(t =>
            {
                var product = products.FirstOrDefault(p => p.Id == t.ProductId);
                return new TransferDto
                {
                    Id = t.Id,
                    TransferNo = !string.IsNullOrEmpty(t.Reference)
                        ? t.Reference
                        : t.Id.ToString().Substring(0, 8).ToUpper(),
                    FromWarehouse = warehouses.FirstOrDefault(w => w.Id == t.FromWarehouseId)?.Name ?? "Unknown",
                    ToWarehouse = warehouses.FirstOrDefault(w => w.Id == t.ToWarehouseId)?.Name ?? "Unknown",
                    ItemSku = product?.Sku ?? "",
                    ItemName = product?.Name ?? "",
                    Qty = t.Quantity,
                    Status = "Completed",
                    RequestedBy = "System",
                    Date = t.Date
                };
            }).ToList());
        }

        [HttpPost("transfers")]
        public async Task<ActionResult<Guid>> CreateTransfer([FromBody] CreateTransferRequest req)
        {
            var product = await _db.Products.FindAsync(req.ProductId);
            if (product == null) return NotFound(new { error = "Product not found" });
            if (!await _db.Warehouses.AnyAsync(w => w.Id == req.FromWarehouseId))
                return NotFound(new { error = "Source warehouse not found" });
            if (!await _db.Warehouses.AnyAsync(w => w.Id == req.ToWarehouseId))
                return NotFound(new { error = "Destination warehouse not found" });

            var sourceBalance = await _db.StockLedgers
                .Where(l => l.ProductId == req.ProductId && l.WarehouseId == req.FromWarehouseId)
                .SumAsync(l => l.QtyIn - l.QtyOut);
            if (sourceBalance < req.Quantity)
                return BadRequest(new { error = $"Insufficient stock in source warehouse. Available: {sourceBalance}" });

            var destBalance = await _db.StockLedgers
                .Where(l => l.ProductId == req.ProductId && l.WarehouseId == req.ToWarehouseId)
                .SumAsync(l => l.QtyIn - l.QtyOut);

            var transfer = new StockTransfer
            {
                Id = Guid.NewGuid(),
                ProductId = req.ProductId,
                FromWarehouseId = req.FromWarehouseId,
                ToWarehouseId = req.ToWarehouseId,
                Quantity = req.Quantity,
                Reference = req.Reference,
                Date = DateTime.UtcNow
            };
            _db.StockTransfers.Add(transfer);

            var refTag = transfer.Id.ToString().Substring(0, 8).ToUpper();
            _db.StockLedgers.Add(new StockLedger
            {
                Id = Guid.NewGuid(), ProductId = req.ProductId, WarehouseId = req.FromWarehouseId,
                Date = DateTime.UtcNow, QtyIn = 0, QtyOut = req.Quantity,
                Balance = sourceBalance - req.Quantity, BranchId = Guid.Empty,
                Reference = $"Transfer-Out:{refTag}", CreatedBy = req.RequestedBy
            });
            _db.StockLedgers.Add(new StockLedger
            {
                Id = Guid.NewGuid(), ProductId = req.ProductId, WarehouseId = req.ToWarehouseId,
                Date = DateTime.UtcNow, QtyIn = req.Quantity, QtyOut = 0,
                Balance = destBalance + req.Quantity, BranchId = Guid.Empty,
                Reference = $"Transfer-In:{refTag}", CreatedBy = req.RequestedBy
            });

            await _db.SaveChangesAsync();
            return Ok(transfer.Id);
        }
    }

    public class InventoryAdjustmentRequest
    {
        public Guid ProductId { get; set; }
        public Guid? WarehouseId { get; set; }
        public int QtyDelta { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string AdjustedBy { get; set; } = "System";
    }

    public class CreateTransferRequest
    {
        public Guid ProductId { get; set; }
        public Guid FromWarehouseId { get; set; }
        public Guid ToWarehouseId { get; set; }
        public int Quantity { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string RequestedBy { get; set; } = "System";
    }

    public class ProductDto
    {
        public Guid Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal CostPrice { get; set; }
        public decimal SellPrice { get; set; }
        public int QtyOnHand { get; set; }
    }

    public class ReorderLevelDto
    {
        public Guid Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int CurrentStock { get; set; }
        public int ReorderLevel { get; set; }
        public string AlertStatus { get; set; } = string.Empty;
    }

    public class AdjustmentDto
    {
        public Guid Id { get; set; }
        public string AdjNo { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string ItemSku { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Warehouse { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public decimal QtyAdjusted { get; set; }
        public string AdjustedBy { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public class TransferDto
    {
        public Guid Id { get; set; }
        public string TransferNo { get; set; } = string.Empty;
        public string FromWarehouse { get; set; } = string.Empty;
        public string ToWarehouse { get; set; } = string.Empty;
        public string ItemSku { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public string Status { get; set; } = string.Empty;
        public string RequestedBy { get; set; } = string.Empty;
        public DateTime Date { get; set; }
    }

    public class StockLedgerDto
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid WarehouseId { get; set; }
        public DateTime Date { get; set; }
        public decimal QtyIn { get; set; }
        public decimal QtyOut { get; set; }
        public decimal Balance { get; set; }
    }
}
