using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Infrastructure.Persistence;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Api.Models.DTOs;
using ITEQ.Server.Infrastructure.Services;

namespace ITEQ.Server.Api.Controllers
{
    /// <summary>
    /// POS Orders API — Manages pending/draft orders (not yet paid/completed)
    /// Orders are POSSale records with Status = "ORDER"
    /// </summary>
    [ApiController]
    [Route("api/pos/orders")]
    [Authorize]
    public class PosOrdersController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        private readonly ILogger<PosOrdersController> _logger;
        private readonly SyncService _syncService;

        public PosOrdersController(ITEQDbContext db, ILogger<PosOrdersController> logger, SyncService syncService)
        {
            _db = db;
            _logger = logger;
            _syncService = syncService;
        }

        /// <summary>
        /// List all pending orders (Status = ORDER)
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<SaleResponse>>> GetOrders(
            [FromQuery] long? storeId,
            [FromQuery] DateTime? dateFrom,
            [FromQuery] DateTime? dateTo,
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            try
            {
                var query = _db.POSSales
                    .Include(s => s.Items)
                    .ThenInclude(i => i.Product)
                    .Include(s => s.Payments)
                    .Where(s => s.Status == "ORDER")
                    .AsQueryable();

                if (storeId.HasValue)
                    query = query.Where(s => s.StoreId == storeId.Value);

                if (dateFrom.HasValue)
                    query = query.Where(s => s.SaleDate >= dateFrom.Value.ToUniversalTime());

                if (dateTo.HasValue)
                    query = query.Where(s => s.SaleDate <= dateTo.Value.ToUniversalTime().AddDays(1).AddTicks(-1));

                if (!string.IsNullOrWhiteSpace(search))
                    query = query.Where(s => s.SaleNo.Contains(search));

                var orders = await query
                    .OrderByDescending(s => s.SaleDate)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var customerIds = orders.Where(s => s.CustomerId.HasValue)
                    .Select(s => s.CustomerId!.Value).Distinct().ToList();
                var customersMap = customerIds.Any()
                    ? await _db.POSCustomers
                        .Where(c => customerIds.Contains(c.Id))
                        .ToDictionaryAsync(c => c.Id, c => c.Name)
                    : new Dictionary<long, string>();

                var response = orders.Select(o => MapToSaleResponse(o, customersMap)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching orders");
                return StatusCode(500, new { error = "Failed to fetch orders", details = ex.Message });
            }
        }

        /// <summary>
        /// Create a new pending order (no inventory deduction, no payment required)
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<SaleResponse>> CreateOrder([FromBody] CreateOrderRequest request)
        {
            if (request == null || request.Items == null || request.Items.Count == 0)
                return BadRequest(new { error = "Order must contain at least one item" });

            try
            {
                var orderDate = request.OrderDate ?? DateTime.UtcNow;
                var order = new POSSale
                {
                    SaleNo = GenerateOrderNo(),
                    StoreId = request.StoreId,
                    CustomerId = request.CustomerId,
                    SaleDate = orderDate,
                    Status = "ORDER",
                    Notes = request.Notes ?? string.Empty,
                    CreatedAt = DateTime.UtcNow
                };

                decimal subtotal = 0;
                decimal taxTotal = 0;
                var orderItems = new List<POSSaleItem>();

                foreach (var itemRequest in request.Items)
                {
                    var product = await _db.POSProducts.FindAsync(itemRequest.ProductId);
                    if (product == null)
                        return BadRequest(new { error = $"Product ID {itemRequest.ProductId} not found" });

                    var unitPrice = itemRequest.UnitPrice ?? product.SellPrice;
                    var discount = itemRequest.Discount ?? 0;
                    var taxRate = product.TaxRate / 100;
                    var lineTax = (unitPrice * itemRequest.Qty) * taxRate;
                    var lineTotal = (unitPrice * itemRequest.Qty) + lineTax - discount;

                    subtotal += unitPrice * itemRequest.Qty;
                    taxTotal += lineTax;

                    orderItems.Add(new POSSaleItem
                    {
                        ProductId = itemRequest.ProductId,
                        Qty = itemRequest.Qty,
                        UnitPrice = unitPrice,
                        TaxRate = product.TaxRate,
                        DiscountAmount = discount,
                        LineTotal = lineTotal,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                order.Subtotal = subtotal;
                order.TaxTotal = taxTotal;
                order.Total = subtotal + taxTotal;

                _db.POSSales.Add(order);
                await _db.SaveChangesAsync();

                foreach (var item in orderItems)
                {
                    item.SaleId = order.Id;
                    _db.POSSaleItems.Add(item);
                }
                await _db.SaveChangesAsync();

                _logger.LogInformation("Order created: {OrderNo} for store {StoreId}", order.SaleNo, request.StoreId);

                // Wire POS order → WMS loading sheet (fire and forget - don't fail the order on sync error)
                _ = _syncService.CreateLoadingSheetAsync(order);

                // Reload with navigation properties for response
                var created = await _db.POSSales
                    .Include(s => s.Items).ThenInclude(i => i.Product)
                    .Include(s => s.Payments)
                    .FirstAsync(s => s.Id == order.Id);

                var customersMap = new Dictionary<long, string>();
                if (created.CustomerId.HasValue)
                {
                    var customer = await _db.POSCustomers.FindAsync(created.CustomerId.Value);
                    if (customer != null) customersMap[customer.Id] = customer.Name;
                }

                return CreatedAtAction(nameof(GetOrderById), new { id = order.Id },
                    MapToSaleResponse(created, customersMap));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                return StatusCode(500, new { error = "Failed to create order", details = ex.Message });
            }
        }

        /// <summary>
        /// Get a single order by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<SaleResponse>> GetOrderById(long id)
        {
            var order = await _db.POSSales
                .Include(s => s.Items).ThenInclude(i => i.Product)
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == id && s.Status == "ORDER");

            if (order == null)
                return NotFound(new { error = $"Order {id} not found" });

            var customersMap = new Dictionary<long, string>();
            if (order.CustomerId.HasValue)
            {
                var customer = await _db.POSCustomers.FindAsync(order.CustomerId.Value);
                if (customer != null) customersMap[customer.Id] = customer.Name;
            }
            return Ok(MapToSaleResponse(order, customersMap));
        }

        /// <summary>
        /// Complete a pending order — requires payment, deducts inventory, sets Status = COMPLETED
        /// </summary>
        [HttpPost("{id}/complete")]
        public async Task<ActionResult<SaleResponse>> CompleteOrder(long id,
            [FromBody] List<PaymentRequest> payments)
        {
            if (payments == null || payments.Count == 0)
                return BadRequest(new { error = "At least one payment is required to complete an order" });

            using var transaction = await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.RepeatableRead);
            try
            {
                var order = await _db.POSSales
                    .Include(s => s.Items).ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(s => s.Id == id && s.Status == "ORDER");

                if (order == null)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { error = $"Pending order {id} not found" });
                }

                // Deduct inventory for each item
                foreach (var item in order.Items)
                {
                    var inventory = await _db.POSInventories
                        .FirstOrDefaultAsync(i => i.StoreId == order.StoreId && i.ProductId == item.ProductId);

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

                    inventory.QtyOnHand -= item.Qty;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    _db.POSInventories.Update(inventory);

                    _db.POSStockMoves.Add(new POSStockMove
                    {
                        ProductId = item.ProductId,
                        StoreId = order.StoreId,
                        MoveType = "SALE_OUT",
                        Qty = item.Qty,
                        UnitCost = item.Product?.CostPrice ?? 0,
                        ReferenceType = "ORDER_COMPLETE",
                        ReferenceId = order.SaleNo,
                        MoveDate = DateTime.UtcNow,
                        Notes = $"Order completion {order.SaleNo}",
                        CreatedAt = DateTime.UtcNow
                    });
                }

                // Validate payment
                var paymentTotal = payments.Sum(p => p.Amount);
                bool hasCredit = payments.Any(p => p.Method.ToUpper() == "CREDIT");
                if (!hasCredit && paymentTotal < order.Total)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { error = "Insufficient payment", expected = order.Total, received = paymentTotal });
                }

                // Create payment records
                foreach (var p in payments)
                {
                    _db.POSPayments.Add(new POSPayment
                    {
                        SaleId = order.Id,
                        Method = p.Method,
                        Amount = p.Amount,
                        RefNo = p.RefNo ?? string.Empty,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                order.Status = "COMPLETED";
                order.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("Order {OrderNo} completed", order.SaleNo);

                // Sync to ERP: StockLedger, GL, Payments (fire and forget)
                var completedPayments = await _db.POSPayments.Where(p => p.SaleId == id).ToListAsync();
                _ = _syncService.SyncSaleToErpAsync(order, order.Items.ToList(), completedPayments);

                var completed = await _db.POSSales
                    .Include(s => s.Items).ThenInclude(i => i.Product)
                    .Include(s => s.Payments)
                    .FirstAsync(s => s.Id == order.Id);

                var customersMap = new Dictionary<long, string>();
                if (completed.CustomerId.HasValue)
                {
                    var customer = await _db.POSCustomers.FindAsync(completed.CustomerId.Value);
                    if (customer != null) customersMap[customer.Id] = customer.Name;
                }
                return Ok(MapToSaleResponse(completed, customersMap));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error completing order {Id}", id);
                return StatusCode(500, new { error = "Failed to complete order", details = ex.Message });
            }
        }

        /// <summary>
        /// Cancel / void a pending order
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelOrder(long id)
        {
            var order = await _db.POSSales.FirstOrDefaultAsync(s => s.Id == id && s.Status == "ORDER");
            if (order == null)
                return NotFound(new { error = $"Pending order {id} not found" });

            order.Status = "VOID";
            order.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Order {OrderNo} voided", order.SaleNo);

            // Cancel linked loading sheet (fire and forget)
            _ = _syncService.CancelLoadingSheetAsync(order.SaleNo);

            return Ok(new { message = $"Order {order.SaleNo} cancelled" });
        }

        private SaleResponse MapToSaleResponse(POSSale sale, Dictionary<long, string>? customersMap = null)
        {
            var customerName = string.Empty;
            if (sale.CustomerId.HasValue && customersMap != null)
                customersMap.TryGetValue(sale.CustomerId.Value, out customerName);

            return new SaleResponse
            {
                Id = sale.Id,
                SaleNo = sale.SaleNo,
                StoreId = sale.StoreId,
                CustomerId = sale.CustomerId,
                CustomerName = customerName ?? string.Empty,
                CashierId = sale.CashierId,
                SaleDate = sale.SaleDate,
                Subtotal = sale.Subtotal,
                DiscountTotal = sale.DiscountTotal,
                TaxTotal = sale.TaxTotal,
                Total = sale.Total,
                Status = sale.Status,
                Notes = sale.Notes ?? string.Empty,
                Items = sale.Items?.Select(i => new SaleItemResponse
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductSku = i.Product?.Sku ?? "",
                    ProductName = i.Product?.Name ?? "",
                    Qty = i.Qty,
                    UnitPrice = i.UnitPrice,
                    TaxRate = i.TaxRate,
                    DiscountAmount = i.DiscountAmount,
                    LineTotal = i.LineTotal
                }).ToList() ?? new List<SaleItemResponse>(),
                Payments = sale.Payments?.Select(p => new PaymentResponse
                {
                    Id = p.Id,
                    Method = p.Method,
                    Amount = p.Amount,
                    RefNo = p.RefNo
                }).ToList() ?? new List<PaymentResponse>()
            };
        }

        private static string GenerateOrderNo()
        {
            var datePrefix = DateTime.UtcNow.ToString("yyyyMMdd");
            var suffix = Guid.NewGuid().ToString("N")[..8].ToUpper();
            return $"ORD-{datePrefix}-{suffix}";
        }
    }
}
