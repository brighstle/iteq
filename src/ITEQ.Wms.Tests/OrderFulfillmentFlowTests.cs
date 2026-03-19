using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Microsoft.EntityFrameworkCore;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using WmsWarehouse = ITEQ.Wms.Domain.Entities.Warehouse;
using WmsProduct = ITEQ.Wms.Domain.Entities.Product;
using WmsLoadingSheet = ITEQ.Wms.Domain.Entities.LoadingSheet;
using ServerWarehouse = ITEQ.Server.Domain.Entities.Warehouse;
using ServerProduct = ITEQ.Server.Domain.Entities.Product;
using ServerLoadingSheet = ITEQ.Server.Domain.Entities.LoadingSheet;

namespace ITEQ.Wms.Tests
{
    /// <summary>
    /// Integration test for complete order fulfillment flow:
    /// Sales Order → Wave Release → Pick → Loading Sheet → Dispatch → Delivery Confirmation → Invoice
    /// </summary>
    public class OrderFulfillmentFlowTests : IAsyncLifetime
    {
        private WmsDbContext _wmsDb;
        private ITEQDbContext _serverDb;
        private OrderFulfillmentOrchestrator _orchestrator;
        private LoadingSheetService _loadingSheetService;
        private DeliveryConfirmationService _deliveryService;
        private WavePlannerService _waveService;

        public async Task InitializeAsync()
        {
            // Setup in-memory databases
            var wmsOptions = new DbContextOptionsBuilder<WmsDbContext>()
                .UseInMemoryDatabase("WmsTestDb_" + Guid.NewGuid())
                .Options;

            var serverOptions = new DbContextOptionsBuilder<ITEQDbContext>()
                .UseInMemoryDatabase("ServerTestDb_" + Guid.NewGuid())
                .Options;

            _wmsDb = new WmsDbContext(wmsOptions);
            _serverDb = new ITEQDbContext(serverOptions);

            // Initialize services
            _loadingSheetService = new LoadingSheetService(_wmsDb, _serverDb);
            _deliveryService = new DeliveryConfirmationService(_wmsDb);
            _waveService = new WavePlannerService(_wmsDb, _serverDb);
            _orchestrator = new OrderFulfillmentOrchestrator(
                _wmsDb, _serverDb, _loadingSheetService, _deliveryService);

            // Seed test data
            await SeedTestDataAsync();
        }

        public Task DisposeAsync()
        {
            _wmsDb.Dispose();
            _serverDb.Dispose();
            return Task.CompletedTask;
        }

        /// <summary>
        /// Complete flow test: Sales Order → Dispatch → Invoice → GL posting
        /// </summary>
        [Fact]
        public async Task CompleteOrderFulfillmentFlow_CreatesInvoiceAndGLEntries()
        {
            // Arrange: Create warehouse, product, customer, sales order
            var warehouseId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var customerId = Guid.NewGuid();
            var branchId = Guid.NewGuid();

            var warehouse = new WmsWarehouse { Id = warehouseId, Code = "WH01", Name = "Main Warehouse" };
            var product = new ServerProduct { Id = productId, Sku = "TEST-001", Name = "Test Product", SellPrice = 100, CostPrice = 50 };
            var customer = new Customer { Id = customerId, Name = "Test Customer", Code = "CUST001" };

            _wmsDb.Warehouses.Add(warehouse);
            _serverDb.Products.Add(product);
            _serverDb.Customers.Add(customer);
            await _wmsDb.SaveChangesAsync();
            await _serverDb.SaveChangesAsync();

            // Arrange: Create sales order
            var salesOrderId = Guid.NewGuid();
            var salesOrder = new SalesOrder
            {
                Id = salesOrderId,
                CustomerId = customerId,
                BranchId = branchId,
                Reference = "SO-001",
                Status = "PENDING",
                OrderDate = DateTime.UtcNow,
                Total = 1000,
                Items = new List<SalesOrderItem>
                {
                    new SalesOrderItem
                    {
                        Id = Guid.NewGuid(),
                        SalesOrderId = salesOrderId,
                        ProductId = productId,
                        Qty = 10,
                        UnitPrice = 100,
                        LineTotal = 1000
                    }
                }
            };

            _serverDb.SalesOrders.Add(salesOrder);
            await _serverDb.SaveChangesAsync();

            // Arrange: Create loading sheet with package
            var loadingSheetId = Guid.NewGuid();
            var packageId = Guid.NewGuid();

            var loadingSheet = new WmsLoadingSheet
            {
                Id = loadingSheetId,
                LoadingSheetNo = "LS-20260319-0001",
                Status = "Planned",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "testuser",
                Packages = new List<LoadingSheetPackage>(),
                Orders = new List<LoadingSheetOrder>
                {
                    new LoadingSheetOrder
                    {
                        Id = Guid.NewGuid(),
                        LoadingSheetId = loadingSheetId,
                        OrderId = salesOrderId,
                        OrderNo = "SO-001",
                        CustomerId = customerId,
                        TotalPackages = 1,
                        TotalQty = 10,
                        TotalWeight = 10
                    }
                }
            };

            var package = new Package
            {
                Id = packageId,
                PackageNo = "PKG-001",
                Status = "Sealed",
                CreatedAt = DateTime.UtcNow,
                Lines = new List<PackageLine>
                {
                    new PackageLine
                    {
                        Id = Guid.NewGuid(),
                        PackageId = packageId,
                        ProductId = productId,
                        Qty = 10,
                        SerialNo = null,
                        LotNo = null
                    }
                }
            };

            loadingSheet.Packages.Add(new LoadingSheetPackage
            {
                Id = Guid.NewGuid(),
                LoadingSheetId = loadingSheetId,
                PackageId = packageId,
                PackageNo = "PKG-001"
            });

            _wmsDb.LoadingSheets.Add(loadingSheet);
            _wmsDb.Packages.Add(package);
            await _wmsDb.SaveChangesAsync();

            // Act: Dispatch and post automatically
            var result = await _orchestrator.DispatchAndPostAsync(
                loadingSheetId, warehouseId, branchId, "testuser");

            // Assert: Fulfillment successful
            if (!result.Success)
            {
                throw new Exception($"Orchestrator failed: {result.Message}", result.Exception);
            }
            Assert.True(result.Success);
            Assert.True(result.StockLedgerPosted);
            Assert.True(result.GLJournalPosted);
            Assert.Equal(1, result.InvoicesCreated);
            Assert.True(result.DeliveryConfirmationsCreated > 0);

            // Assert: Loading sheet marked as dispatched
            var updatedSheet = await _wmsDb.LoadingSheets.FindAsync(loadingSheetId);
            Assert.Equal("Dispatched", updatedSheet.Status);
            Assert.NotNull(updatedSheet.DispatchedAt);

            // Assert: Stock ledger posted (inventory deducted)
            var ledgerEntries = await _serverDb.StockLedgers
                .Where(l => l.ProductId == productId && l.WarehouseId == warehouseId)
                .ToListAsync();

            Assert.NotEmpty(ledgerEntries);
            var totalQtyOut = ledgerEntries.Sum(l => l.QtyOut);
            Assert.Equal(10, totalQtyOut);

            // Assert: Invoice created
            var invoices = await _serverDb.Invoices
                .Where(i => i.SalesOrderId == salesOrderId)
                .ToListAsync();

            Assert.Single(invoices);
            var invoice = invoices.First();
            Assert.Equal("OPEN", invoice.Status);
            Assert.Equal(1000, invoice.Amount);

            // Assert: GL entries posted
            var glEntries = await _serverDb.GLJournals
                .Where(j => j.Reference == loadingSheet.LoadingSheetNo)
                .ToListAsync();

            Assert.NotEmpty(glEntries);

            // Assert: Delivery confirmation created
            var confirmations = await _deliveryService.GetByLoadingSheetAsync(loadingSheetId);
            Assert.NotEmpty(confirmations);
            var confirmation = confirmations.First();
            Assert.Equal("PENDING", confirmation.Status);
        }

        /// <summary>
        /// Test delivery confirmation with partial delivery
        /// </summary>
        [Fact]
        public async Task DeliveryConfirmation_WithPartialDelivery_CreatesException()
        {
            // Arrange: Create confirmation
            var confirmationId = Guid.NewGuid();
            var loadingSheetId = Guid.NewGuid();
            var loadingSheet = new WmsLoadingSheet
            {
                Id = loadingSheetId,
                LoadingSheetNo = "LS-TEST-001",
                Status = "Dispatched",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "testuser",
                Packages = new List<LoadingSheetPackage>()
            };

            _wmsDb.LoadingSheets.Add(loadingSheet);
            await _wmsDb.SaveChangesAsync();

            var confirmation = await _deliveryService.CreateDeliveryConfirmationAsync(
                loadingSheetId, "testuser");

            // Manually set expected qty for test (simulating actual package line quantities)
            _wmsDb.DeliveryConfirmations.Update(confirmation);
            confirmation.QtyExpected = 100;
            await _wmsDb.SaveChangesAsync();

            // Act: Confirm with partial delivery (80 of 100 units)
            var lineConfirmations = new List<DeliveryLineConfirmation>
            {
                new DeliveryLineConfirmation
                {
                    PackageLineId = Guid.NewGuid(),
                    QtyExpected = 100,
                    QtyDelivered = 80,
                    Condition = "Good"
                }
            };

            var updatedConfirmation = await _deliveryService.ConfirmDeliveryAsync(
                confirmation.Id,
                "driver123",
                null,
                null,
                "Delivered 80 units, 20 units requested rescheduling",
                lineConfirmations);

            // Assert: Status is PARTIAL
            Assert.Equal("PARTIAL", updatedConfirmation.Status);

            // Assert: Exception created for partial delivery
            var exceptions = await _deliveryService.GetOpenExceptionsAsync();
            Assert.NotEmpty(exceptions.Where(e => e.DeliveryConfirmationId == confirmation.Id));
        }

        /// <summary>
        /// Test delivery exception handling (refused delivery)
        /// </summary>
        [Fact]
        public async Task DeliveryException_Refused_StatusUpdated()
        {
            // Arrange: Create confirmation
            var loadingSheetId = Guid.NewGuid();
            var loadingSheet = new WmsLoadingSheet
            {
                Id = loadingSheetId,
                LoadingSheetNo = "LS-REFUSED-001",
                Status = "Dispatched",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "testuser"
            };

            _wmsDb.LoadingSheets.Add(loadingSheet);
            await _wmsDb.SaveChangesAsync();

            var confirmation = await _deliveryService.CreateDeliveryConfirmationAsync(
                loadingSheetId, "testuser");

            // Act: Record refused delivery
            var updatedConfirmation = await _deliveryService.RecordDeliveryExceptionAsync(
                confirmation.Id,
                "REFUSED",
                "Customer refused delivery - damaged goods",
                "driver123",
                100);

            // Assert: Status is REFUSED
            Assert.Equal("REFUSED", updatedConfirmation.Status);
            Assert.Equal("REFUSED", updatedConfirmation.ExceptionCode);
            Assert.NotNull(updatedConfirmation.ExceptionAt);
        }

        // ============ PRIVATE HELPERS ============

        private async Task SeedTestDataAsync()
        {
            // Create PostingProfiles for GL posting (if needed)
            // This would be done by migrations in production

            await _wmsDb.SaveChangesAsync();
            await _serverDb.SaveChangesAsync();
        }
    }
}
