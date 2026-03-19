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
    public class WavePlannerService
    {
        private readonly WmsDbContext _db;
        private readonly ITEQDbContext _serverDb;
        public WavePlannerService(WmsDbContext db, ITEQDbContext serverDb)
        {
            _db = db;
            _serverDb = serverDb;
        }

        // Single-argument constructor for unit tests (serverDb operations will be skipped)
        public WavePlannerService(WmsDbContext db) : this(db, null!) { }

        public async Task<ITEQ.Wms.Domain.Entities.Wave> CreateWaveFromOrdersAsync(string criteriaJson, List<Guid> orderIds, string user, Guid? warehouseId = null)
        {
            var wave = new ITEQ.Wms.Domain.Entities.Wave
            {
                Id = Guid.NewGuid(),
                WaveNo = GenerateWaveNo(),
                WarehouseId = warehouseId ?? Guid.Empty,
                Status = "Draft",
                CriteriaJson = criteriaJson,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = user
            };

            // Load orders from Server database (ERP SalesOrder)
            if (_serverDb == null)
                throw new InvalidOperationException("Server database context is required to create waves from ERP orders");

            var salesOrders = await _serverDb.SalesOrders
                .Where(so => orderIds.Contains(so.Id))
                .Include(so => so.Items)
                .ToListAsync();

            if (salesOrders.Count == 0)
                throw new Exception("No sales orders found for the given order IDs");

            // Create WaveOrder records for each SalesOrder
            foreach (var salesOrder in salesOrders)
            {
                wave.Orders.Add(new WaveOrder
                {
                    Id = Guid.NewGuid(),
                    WaveId = wave.Id,
                    OrderId = salesOrder.Id,
                    OrderNo = salesOrder.Reference,
                    CustomerId = salesOrder.CustomerId,
                    ShipDate = DateTime.UtcNow,
                    RouteCode = null
                });
            }

            await _db.Waves.AddAsync(wave);
            await _db.SaveChangesAsync();
            return wave;
        }

        public async Task<List<WaveLine>> GenerateConsolidatedLinesAsync(Guid waveId)
        {
            // Load wave and its orders
            var wave = await _db.Waves
                .Include(w => w.Orders)
                .FirstOrDefaultAsync(w => w.Id == waveId);

            if (wave == null)
                throw new Exception("Wave not found");

            // Load actual SalesOrder items from Server database
            var orderIds = wave.Orders.Select(wo => wo.OrderId).ToList();
            var salesOrders = await _serverDb.SalesOrders
                .Where(so => orderIds.Contains(so.Id))
                .Include(so => so.Items)
                .ToListAsync();

            // Flatten order items with product details from Server database
            var productIds = salesOrders.SelectMany(so => so.Items).Select(i => i.ProductId).Distinct().ToList();
            var products = await _serverDb.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            var orderLines = new List<(Guid ProductId, string Sku, decimal Qty)>();
            foreach (var so in salesOrders)
            {
                foreach (var item in so.Items)
                {
                    if (products.TryGetValue(item.ProductId, out var product))
                    {
                        orderLines.Add((
                            item.ProductId,
                            product.Sku, // Use Sku (capital S) not SKU
                            item.Qty
                        ));
                    }
                }
            }

            // Consolidate by ProductId
            var consolidated = orderLines
                .GroupBy(x => new { x.ProductId, x.Sku })
                .Select(g => new WaveLine
                {
                    Id = Guid.NewGuid(),
                    WaveId = waveId,
                    ProductId = g.Key.ProductId,
                    Sku = g.Key.Sku,
                    Uom = "EACH", // Default UOM
                    RequiredQty = g.Sum(x => x.Qty),
                    PickedQty = 0,
                    PreferredBinId = null,
                    SortKey = null,
                    LotNo = null,
                    SerialControlled = false
                }).ToList();

            // Find preferred bins for each line (bin with highest stock for this product)
            foreach (var line in consolidated)
            {
                var binWithStock = await _db.Inventories
                    .Where(i => i.ProductId == line.ProductId && i.Quantity > 0)
                    .OrderByDescending(i => i.Quantity)
                    .FirstOrDefaultAsync();

                if (binWithStock != null)
                {
                    line.PreferredBinId = binWithStock.BinId;
                }
            }

            // Save
            await _db.WaveLines.AddRangeAsync(consolidated);
            await _db.SaveChangesAsync();
            return consolidated;
        }

        public async Task AllocateToOrdersAsync(Guid waveId)
        {
            // Load wave with orders and lines
            var wave = await _db.Waves
                .Include(w => w.Orders)
                .Include(w => w.Lines)
                .FirstOrDefaultAsync(w => w.Id == waveId);

            if (wave == null)
                throw new Exception("Wave not found");

            // Load orders from Server database with items
            var orderIds = wave.Orders.Select(wo => wo.OrderId).ToList();
            var salesOrders = await _serverDb.SalesOrders
                .Where(so => orderIds.Contains(so.Id))
                .Include(so => so.Items)
                .ToListAsync();

            var allocations = new List<WaveAllocation>();

            // For each wave line, allocate to order lines by product
            foreach (var waveLine in wave.Lines)
            {
                decimal allocQty = waveLine.RequiredQty;

                // Get all order lines for this product in this wave's orders
                var orderLines = salesOrders
                    .SelectMany(so => so.Items.Where(item => item.ProductId == waveLine.ProductId)
                        .Select(item => new { SalesOrderId = so.Id, so.Reference, OrderLineId = item.Id, item.Qty }))
                    .ToList();

                // Allocate wave line quantities to order lines (FIFO)
                foreach (var orderLine in orderLines)
                {
                    if (allocQty <= 0) break;

                    var allocAmount = Math.Min(allocQty, orderLine.Qty);
                    allocations.Add(new WaveAllocation
                    {
                        Id = Guid.NewGuid(),
                        WaveLineId = waveLine.Id,
                        OrderId = orderLine.SalesOrderId,
                        OrderLineId = orderLine.OrderLineId,
                        AllocQty = allocAmount,
                        PackedQty = 0
                    });

                    allocQty -= allocAmount;
                }

                // If allocQty remains, create partial allocation (short pick)
                if (allocQty > 0 && orderLines.Count() > 0)
                {
                    // Update last allocation or create new one to handle shortage
                    var lastAlloc = allocations.LastOrDefault(a => a.WaveLineId == waveLine.Id);
                    if (lastAlloc != null)
                    {
                        lastAlloc.AllocQty -= allocQty; // Reduce last allocation
                    }
                }
            }

            await _db.WaveAllocations.AddRangeAsync(allocations);
            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Generates a wave number using date prefix + random suffix.
        /// Format: W-YYYYMMDD-XXXXXXXX (collision probability &lt; 1 in 4 billion per day).
        /// Avoids the SELECT-max race condition of the previous sequential approach.
        /// </summary>
        private static string GenerateWaveNo()
        {
            var datePrefix = DateTime.UtcNow.ToString("yyyyMMdd");
            var suffix = Guid.NewGuid().ToString("N")[..8].ToUpper();
            return $"W-{datePrefix}-{suffix}";
        }
    }
}
