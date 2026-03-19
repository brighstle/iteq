using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Infrastructure.Persistence;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Api.Models.DTOs;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using ITEQ.Server.Infrastructure.Services;

namespace ITEQ.Server.Api.Controllers
{
    /// <summary>
    /// POS Sales API Controller
    /// Handles creation of POS sales with transactional guarantees and inventory management
    /// </summary>
    [ApiController]
    [Route("api/pos-sales")]  // Changed route to bypass routing issue
    public class PosSalesController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        private readonly ILogger<PosSalesController> _logger;
        private readonly IConfiguration _config;
        private readonly HttpClient _httpClient;
        private readonly SyncService _syncService;

        public PosSalesController(ITEQDbContext db, ILogger<PosSalesController> logger, IConfiguration config, HttpClient httpClient, SyncService syncService)
        {
            _db = db;
            _logger = logger;
            _config = config;
            _httpClient = httpClient;
            _syncService = syncService;
        }

        /// <summary>
        /// Get daily sales summary for dashboard KPI
        /// </summary>
        [HttpGet("/api/pos/daily-summary")]  // Alias route
        [HttpGet("daily-summary")]
        public async Task<ActionResult<DailySummaryDto>> GetDailySummary([FromQuery] DateTime? date = null)
        {
            var targetDate = (date ?? DateTime.UtcNow).Date;
            var dayStart = targetDate.ToUniversalTime();
            var dayEnd = dayStart.AddDays(1).AddTicks(-1);

            var todaySales = await _db.POSSales
                .Where(s => s.SaleDate >= dayStart && s.SaleDate <= dayEnd && s.Status == "COMPLETED")
                .ToListAsync();

            var totalRevenue = todaySales.Sum(s => s.Total);

            return Ok(new DailySummaryDto { TotalRevenue = totalRevenue });
        }

        /// <summary>
        /// Simple test endpoint to verify controller is registered
        /// </summary>
        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new { message = "POS controller test endpoint working!" });
        }

        /// <summary>
        /// Debug endpoint to test route registration
        /// </summary>
        [HttpGet("debug-list")]
        public async Task<IActionResult> DebugList()
        {
            var count = await _db.POSSales.CountAsync();
            return Ok(new { message = "Debug endpoint works", salesCount = count });
        }

        /// <summary>
        /// Get all sales (for reports grouping by client)
        /// </summary>
        [HttpGet("list")]
        public async Task<ActionResult<dynamic>> GetSalesList([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.POSSales.Include(s => s.Items).AsQueryable();
                if (dateFrom.HasValue) query = query.Where(s => s.SaleDate >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(s => s.SaleDate <= dateTo.Value);

                var sales = await query
                    .Select(s => new
                    {
                        s.Id,
                        s.SaleNo,
                        s.SaleDate,
                        s.Total,
                        GrandTotal = s.Total,
                        s.TaxTotal,
                        s.DiscountTotal,
                        DiscountAmount = s.DiscountTotal,
                        s.Status,
                        Items = s.Items.Select(i => new
                        {
                            i.ProductId,
                            ProductName = i.Product.Name,
                            i.Qty,
                            i.UnitPrice,
                            i.LineTotal
                        }).ToList()
                    })
                    .ToListAsync();

                return Ok(sales);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in GetSalesList: {ex.Message}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Create a new POS sale with inventory deduction and WMS tracking
        /// </summary>
        [HttpPost("sales")]
        public async Task<ActionResult<CreateSaleResponse>> CreateSale([FromBody] CreateSaleRequest request)
        {
            // Use transaction for consistency (inventory deduction must succeed with sale creation)
            using var transaction = await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.RepeatableRead);

            try
            {
                if (request?.Items == null || request.Items.Count == 0)
                {
                    return BadRequest(new { error = "Sale must have at least one item" });
                }

                // Generate sale number
                var saleNo = $"SA{DateTime.UtcNow:yyyyMMddHHmmss}";

                // Create sale record
                var sale = new POSSale
                {
                    Id = DateTime.UtcNow.Ticks,
                    SaleNo = saleNo,
                    StoreId = request.StoreId,
                    CustomerId = request.CustomerId,
                    SaleDate = string.IsNullOrEmpty(request.SaleDate)
                        ? DateTime.UtcNow
                        : DateTime.Parse(request.SaleDate),
                    Status = "COMPLETED",
                    Subtotal = 0,
                    TaxTotal = 0,
                    DiscountTotal = 0,
                    Total = 0,
                    CreatedAt = DateTime.UtcNow
                };

                // Create line items and validate inventory
                var items = new List<POSSaleItem>();
                decimal subtotal = 0;
                decimal totalTax = 0;

                foreach (var item in request.Items)
                {
                    // Validate stock exists and is sufficient
                    var inventory = await _db.POSInventories
                        .FirstOrDefaultAsync(i => i.StoreId == request.StoreId && i.ProductId == item.ProductId);

                    if (inventory == null || inventory.QtyOnHand < item.Qty)
                    {
                        await transaction.RollbackAsync();
                        var avail = inventory?.QtyOnHand ?? 0;
                        return BadRequest(new
                        {
                            error = $"Insufficient stock for product ID {item.ProductId}",
                            requested = item.Qty,
                            available = avail
                        });
                    }

                    // Get product for cost price (needed for stock movement)
                    var product = await _db.POSProducts.FindAsync(item.ProductId);
                    if (product == null)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest(new { error = $"Product ID {item.ProductId} not found" });
                    }

                    var lineTotal = item.UnitPrice * item.Qty;
                    var taxAmount = lineTotal * 0.16m; // 16% VAT for Kenya

                    items.Add(new POSSaleItem
                    {
                        Id = DateTime.UtcNow.Ticks + items.Count,
                        SaleId = sale.Id,
                        ProductId = item.ProductId,
                        Qty = item.Qty,
                        UnitPrice = item.UnitPrice,
                        TaxRate = 16,
                        DiscountAmount = item.Discount,
                        LineTotal = lineTotal,
                        CreatedAt = DateTime.UtcNow
                    });

                    // Deduct inventory from store inventory
                    inventory.QtyOnHand -= item.Qty;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    _db.POSInventories.Update(inventory);

                    // Create WMS stock movement entry for audit trail
                    _db.POSStockMoves.Add(new POSStockMove
                    {
                        ProductId = item.ProductId,
                        StoreId = request.StoreId,
                        MoveType = "SALE_OUT",
                        Qty = item.Qty,
                        UnitCost = product.CostPrice,
                        ReferenceType = "DIRECT_SALE",
                        ReferenceId = saleNo,
                        MoveDate = DateTime.UtcNow,
                        Notes = $"POS Sale {saleNo}",
                        CreatedAt = DateTime.UtcNow
                    });

                    subtotal += lineTotal;
                    totalTax += taxAmount;
                }

                sale.Subtotal = subtotal;
                sale.TaxTotal = totalTax;
                sale.DiscountTotal = request.DiscountAmount ?? 0;
                sale.Total = subtotal + totalTax - sale.DiscountTotal;

                // Create payments
                var payments = new List<POSPayment>();
                foreach (var payment in request.Payments ?? new())
                {
                    payments.Add(new POSPayment
                    {
                        Id = DateTime.UtcNow.Ticks + payments.Count,
                        SaleId = sale.Id,
                        Method = payment.Method,
                        Amount = payment.Amount,
                        RefNo = payment.RefNo ?? "",
                        CreatedAt = DateTime.UtcNow
                    });
                }

                // Save all changes atomically
                _db.POSSales.Add(sale);
                _db.POSSaleItems.AddRange(items);
                _db.POSPayments.AddRange(payments);
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation($"POS Sale {saleNo} created successfully with inventory deduction");

                // Sync to ERP systems (async, non-blocking)
                _ = _syncService.SyncSaleToErpAsync(sale, items, payments);

                // Calculate change
                var totalPaid = payments.Sum(p => p.Amount);
                var change = totalPaid - sale.Total;

                return Ok(new CreateSaleResponse
                {
                    SaleNo = saleNo,
                    Total = sale.Total,
                    Change = change > 0 ? change : 0
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError($"Error creating POS sale: {ex.Message}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get sales grouped by cashier
        /// </summary>
        [HttpGet("by-cashier")]
        public async Task<ActionResult<List<object>>> GetSalesByCashier([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var query = _db.POSSales.Include(s => s.Items).AsQueryable();
            if (dateFrom.HasValue) query = query.Where(s => s.SaleDate >= dateFrom.Value);
            if (dateTo.HasValue) query = query.Where(s => s.SaleDate <= dateTo.Value);
            var grouped = await query.GroupBy(s => s.CashierId)
                .Select(g => new {
                    CashierId = g.Key,
                    TransactionCount = g.Count(),
                    Total = g.Sum(s => s.Total)
                }).ToListAsync();
            return Ok(grouped);
        }

        /// <summary>
        /// Get sales grouped by store
        /// </summary>
        [HttpGet("by-store")]
        public async Task<ActionResult<List<object>>> GetSalesByStore([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var query = _db.POSSales.Include(s => s.Items).AsQueryable();
            if (dateFrom.HasValue) query = query.Where(s => s.SaleDate >= dateFrom.Value);
            if (dateTo.HasValue) query = query.Where(s => s.SaleDate <= dateTo.Value);
            var grouped = await query.GroupBy(s => s.StoreId)
                .Select(g => new {
                    StoreId = g.Key,
                    TransactionCount = g.Count(),
                    Total = g.Sum(s => s.Total)
                }).ToListAsync();
            return Ok(grouped);
        }

        /// <summary>
        /// Get Z report (End of Shift summary)
        /// </summary>
        [HttpGet("z-report")]
        public async Task<ActionResult<object>> GetZReport([FromQuery] DateTime? date, [FromQuery] long? storeId)
        {
            var targetDate = (date ?? DateTime.UtcNow).Date;
            var dayStart = targetDate.ToUniversalTime();
            var dayEnd = dayStart.AddDays(1).AddTicks(-1);
            var query = _db.POSSales.Where(s => s.SaleDate >= dayStart && s.SaleDate <= dayEnd && s.Status == "COMPLETED");
            if (storeId.HasValue) query = query.Where(s => s.StoreId == storeId.Value);
            var sales = await query.ToListAsync();
            var total = sales.Sum(s => s.Total);
            var count = sales.Count;
            return Ok(new { Date = targetDate, TransactionCount = count, Total = total });
        }

        /// <summary>
        /// Get payment methods summary
        /// </summary>
        [HttpGet("payment-summary")]
        public async Task<ActionResult<List<object>>> GetPaymentSummary([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var query = _db.POSSales.Include(s => s.Payments).AsQueryable();
            if (dateFrom.HasValue) query = query.Where(s => s.SaleDate >= dateFrom.Value);
            if (dateTo.HasValue) query = query.Where(s => s.SaleDate <= dateTo.Value);
            var payments = await query.SelectMany(s => s.Payments).ToListAsync();
            var grouped = payments.GroupBy(p => p.Method)
                .Select(g => new {
                    Method = g.Key,
                    Count = g.Count(),
                    Total = g.Sum(p => p.Amount)
                }).ToList();
            return Ok(grouped);
        }

        /// <summary>
        /// Get returns and refunds
        /// </summary>
        [HttpGet("returns")]
        public async Task<ActionResult<List<object>>> GetReturns([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var query = _db.POSSales.Where(s => s.Status == "RETURN");
            if (dateFrom.HasValue) query = query.Where(s => s.SaleDate >= dateFrom.Value);
            if (dateTo.HasValue) query = query.Where(s => s.SaleDate <= dateTo.Value);
            var returns = await query.ToListAsync();
            return Ok(returns);
        }

        /// <summary>
        /// Get sales grouped by product
        /// </summary>
        [HttpGet("by-product")]
        public async Task<ActionResult<List<object>>> GetSalesByProduct([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.POSSaleItems
                    .Include(i => i.Product)
                    .Include(i => i.Sale)
                    .Where(i => i.Sale.Status == "COMPLETED")
                    .AsQueryable();

                if (dateFrom.HasValue) query = query.Where(i => i.Sale.SaleDate >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(i => i.Sale.SaleDate <= dateTo.Value);

                var grouped = await query
                    .GroupBy(i => new { i.ProductId, i.Product.Name, i.UnitPrice })
                    .Select(g => new
                    {
                        ProductId = g.Key.ProductId,
                        ProductName = g.Key.Name,
                        UnitPrice = g.Key.UnitPrice,
                        QuantitySold = g.Sum(i => i.Qty),
                        TotalRevenue = g.Sum(i => i.LineTotal),
                        TransactionCount = g.Count()
                    })
                    .OrderByDescending(x => x.TotalRevenue)
                    .ToListAsync();

                return Ok(grouped);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in GetSalesByProduct: {ex.Message}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get sales grouped by customer
        /// </summary>
        [HttpGet("by-customer")]
        public async Task<ActionResult<List<object>>> GetSalesByCustomer([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            try
            {
                var query = _db.POSSales
                    .Include(s => s.Items)
                    .Where(s => s.Status == "COMPLETED")
                    .AsQueryable();

                if (dateFrom.HasValue) query = query.Where(s => s.SaleDate >= dateFrom.Value);
                if (dateTo.HasValue) query = query.Where(s => s.SaleDate <= dateTo.Value);

                var grouped = await query
                    .GroupBy(s => s.CustomerId)
                    .Select(g => new
                    {
                        CustomerId = g.Key,
                        TransactionCount = g.Count(),
                        TotalAmount = g.Sum(s => s.Total),
                        AverageTransaction = g.Average(s => s.Total)
                    })
                    .Where(x => x.CustomerId.HasValue)
                    .OrderByDescending(x => x.TotalAmount)
                    .ToListAsync();

                return Ok(grouped);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in GetSalesByCustomer: {ex.Message}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // ...existing code...
    }

    public class DailySummaryDto
    {
        public decimal TotalRevenue { get; set; }
    }

    public class CreateSaleRequest
    {
        public long StoreId { get; set; }
        public long CustomerId { get; set; }
        public string? SaleDate { get; set; }
        public List<CreateSaleItem>? Items { get; set; }
        public List<CreateSalePayment>? Payments { get; set; }
        public decimal? DiscountAmount { get; set; }
    }

    public class CreateSaleItem
    {
        public long ProductId { get; set; }
        public int Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
    }

    public class CreateSalePayment
    {
        public string Method { get; set; } = "";
        public decimal Amount { get; set; }
        public string? RefNo { get; set; }
    }

    public class CreateSaleResponse
    {
        public string SaleNo { get; set; } = "";
        public decimal Total { get; set; }
        public decimal Change { get; set; }
    }
}
