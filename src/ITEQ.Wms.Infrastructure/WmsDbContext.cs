using Microsoft.EntityFrameworkCore;
using ITEQ.Wms.Domain.Entities;

namespace ITEQ.Wms.Infrastructure {
    public class WmsDbContext : DbContext {
        // ---- Master data structure ----
        public DbSet<Warehouse> Warehouses => Set<Warehouse>();
        public DbSet<Zone> Zones => Set<Zone>();
        public DbSet<Aisle> Aisles => Set<Aisle>();
        public DbSet<Rack> Racks => Set<Rack>();
        public DbSet<Shelf> Shelves => Set<Shelf>();
        public DbSet<Location> Locations => Set<Location>();
        public DbSet<Bin> Bins => Set<Bin>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductUom> ProductUoms => Set<ProductUom>();

        // ---- Inventory control ----
        public DbSet<Inventory> Inventories => Set<Inventory>();
        public DbSet<SerialNumber> SerialNumbers => Set<SerialNumber>();
        public DbSet<LotNumber> LotNumbers => Set<LotNumber>();
        public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
        public DbSet<WmsStockLedger> WmsStockLedger => Set<WmsStockLedger>();
        public DbSet<InventoryBalance> InventoryBalances => Set<InventoryBalance>();
        public DbSet<WmsFifoLayer> FifoLayers => Set<WmsFifoLayer>();

        // ---- Inbound / Receiving ----
        public DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
        public DbSet<PurchaseReceiptLine> PurchaseReceiptLines => Set<PurchaseReceiptLine>();
        public DbSet<PutawayTask> PutawayTasks => Set<PutawayTask>();

        // ---- Sales & Reservations ----
        public DbSet<WmsSalesOrder> SalesOrders => Set<WmsSalesOrder>();
        public DbSet<WmsSalesOrderLine> SalesOrderLines => Set<WmsSalesOrderLine>();
        public DbSet<Reservation> Reservations => Set<Reservation>();

        // ---- Stock accuracy ----
        public DbSet<StockCount> StockCounts => Set<StockCount>();
        public DbSet<StockCountLine> StockCountLines => Set<StockCountLine>();
        public DbSet<WmsAdjustment> Adjustments => Set<WmsAdjustment>();
        public DbSet<WmsAdjustmentLine> AdjustmentLines => Set<WmsAdjustmentLine>();
        public DbSet<ReplenishmentTask> ReplenishmentTasks => Set<ReplenishmentTask>();

        // ---- Audit / control ----
        public DbSet<WmsAuditLog> AuditLogs => Set<WmsAuditLog>();
        public DbSet<DocumentSequence> DocumentSequences => Set<DocumentSequence>();
        public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

        // ---- Wave Picking, Packing, Loading Sheet ----
        public DbSet<Wave> Waves => Set<Wave>();
        public DbSet<WaveOrder> WaveOrders => Set<WaveOrder>();
        public DbSet<WaveLine> WaveLines => Set<WaveLine>();
        public DbSet<WaveAllocation> WaveAllocations => Set<WaveAllocation>();
        public DbSet<WavePick> WavePicks => Set<WavePick>();
        public DbSet<Package> Packages => Set<Package>();
        public DbSet<PackageLine> PackageLines => Set<PackageLine>();
        public DbSet<LoadingSheet> LoadingSheets => Set<LoadingSheet>();
        public DbSet<LoadingSheetOrder> LoadingSheetOrders => Set<LoadingSheetOrder>();
        public DbSet<LoadingSheetPackage> LoadingSheetPackages => Set<LoadingSheetPackage>();

        // ---- Returns Management (Phase 2B) ----
        public DbSet<ReturnReason> ReturnReasons => Set<ReturnReason>();
        public DbSet<ReturnHeader> ReturnHeaders => Set<ReturnHeader>();
        public DbSet<ReturnLine> ReturnLines => Set<ReturnLine>();
        public DbSet<ReturnReceiptLine> ReturnReceiptLines => Set<ReturnReceiptLine>();
        public DbSet<ReturnAuditLog> ReturnAuditLogs => Set<ReturnAuditLog>();

        // ---- Driver & Vehicle Master Data (Phase 3B) ----
        public DbSet<Driver> Drivers => Set<Driver>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();

        // ---- Delivery Confirmation & Proof of Delivery (Phase 3A+B) ----
        public DbSet<DeliveryConfirmation> DeliveryConfirmations => Set<DeliveryConfirmation>();
        public DbSet<DeliveryLineConfirmation> DeliveryLineConfirmations => Set<DeliveryLineConfirmation>();
        public DbSet<DeliveryException> DeliveryExceptions => Set<DeliveryException>();

        // ---- Putaway Automation (Phase 2B) ----
        public DbSet<PutawayRule> PutawayRules => Set<PutawayRule>();
        public DbSet<PutawayZoneAssignment> PutawayZoneAssignments => Set<PutawayZoneAssignment>();
        public DbSet<PutawayTaskLog> PutawayTaskLogs => Set<PutawayTaskLog>();

        public WmsDbContext(DbContextOptions<WmsDbContext> options) : base(options) {}

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            // Table name mappings (all use wms_ prefix)
            modelBuilder.Entity<Warehouse>().ToTable("wms_warehouses");
            modelBuilder.Entity<Zone>().ToTable("wms_zones");
            modelBuilder.Entity<Aisle>().ToTable("wms_aisles");
            modelBuilder.Entity<Rack>().ToTable("wms_racks");
            modelBuilder.Entity<Shelf>().ToTable("wms_shelves");
            modelBuilder.Entity<Location>().ToTable("wms_locations");
            modelBuilder.Entity<Bin>().ToTable("wms_bins");
            modelBuilder.Entity<Product>().ToTable("wms_products");
            modelBuilder.Entity<ProductUom>().ToTable("wms_product_uoms");
            modelBuilder.Entity<Inventory>().ToTable("wms_inventories");
            modelBuilder.Entity<SerialNumber>().ToTable("wms_serial_numbers");
            modelBuilder.Entity<LotNumber>().ToTable("wms_lot_numbers");
            modelBuilder.Entity<InventoryTransaction>().ToTable("wms_inventory_transactions");
            modelBuilder.Entity<WmsStockLedger>().ToTable("wms_stock_ledger");
            modelBuilder.Entity<InventoryBalance>().ToTable("wms_inventory_balances");
            modelBuilder.Entity<WmsFifoLayer>().ToTable("wms_fifo_layers");
            modelBuilder.Entity<PurchaseReceipt>().ToTable("wms_purchase_receipts");
            modelBuilder.Entity<PurchaseReceiptLine>().ToTable("wms_purchase_receipt_lines");
            modelBuilder.Entity<PutawayTask>().ToTable("wms_putaway_tasks");
            modelBuilder.Entity<WmsSalesOrder>().ToTable("wms_sales_orders");
            modelBuilder.Entity<WmsSalesOrderLine>().ToTable("wms_sales_order_lines");
            modelBuilder.Entity<Reservation>().ToTable("wms_reservations");
            modelBuilder.Entity<StockCount>().ToTable("wms_stock_counts");
            modelBuilder.Entity<StockCountLine>().ToTable("wms_stock_count_lines");
            modelBuilder.Entity<WmsAdjustment>().ToTable("wms_adjustments");
            modelBuilder.Entity<WmsAdjustmentLine>().ToTable("wms_adjustment_lines");
            modelBuilder.Entity<ReplenishmentTask>().ToTable("wms_replenishment_tasks");
            modelBuilder.Entity<WmsAuditLog>().ToTable("wms_audit_logs");
            modelBuilder.Entity<DocumentSequence>().ToTable("wms_document_sequences");
            modelBuilder.Entity<IdempotencyKey>().ToTable("wms_idempotency_keys");
            modelBuilder.Entity<Wave>().ToTable("wms_waves");
            modelBuilder.Entity<WaveOrder>().ToTable("wms_wave_orders");
            modelBuilder.Entity<WaveLine>().ToTable("wms_wave_lines");
            modelBuilder.Entity<WaveAllocation>().ToTable("wms_wave_allocations");
            modelBuilder.Entity<WavePick>().ToTable("wms_wave_picks");
            modelBuilder.Entity<Package>().ToTable("wms_packages");
            modelBuilder.Entity<PackageLine>().ToTable("wms_package_lines");
            modelBuilder.Entity<LoadingSheet>().ToTable("wms_loading_sheets");
            modelBuilder.Entity<LoadingSheetOrder>().ToTable("wms_loading_sheet_orders");
            modelBuilder.Entity<LoadingSheetPackage>().ToTable("wms_loading_sheet_packages");
            modelBuilder.Entity<ReturnReason>().ToTable("wms_return_reasons");
            modelBuilder.Entity<ReturnHeader>().ToTable("wms_return_headers");
            modelBuilder.Entity<ReturnLine>().ToTable("wms_return_lines");
            modelBuilder.Entity<ReturnReceiptLine>().ToTable("wms_return_receipt_lines");
            modelBuilder.Entity<ReturnAuditLog>().ToTable("wms_return_audit_logs");
            modelBuilder.Entity<Driver>().ToTable("wms_drivers");
            modelBuilder.Entity<Vehicle>().ToTable("wms_vehicles");
            modelBuilder.Entity<DeliveryConfirmation>().ToTable("wms_delivery_confirmations");
            modelBuilder.Entity<DeliveryLineConfirmation>().ToTable("wms_delivery_line_confirmations");
            modelBuilder.Entity<DeliveryException>().ToTable("wms_delivery_exceptions");
            modelBuilder.Entity<PutawayRule>().ToTable("wms_putaway_rules");
            modelBuilder.Entity<PutawayZoneAssignment>().ToTable("wms_putaway_zone_assignments");
            modelBuilder.Entity<PutawayTaskLog>().ToTable("wms_putaway_task_logs");

            // Indexes
            modelBuilder.Entity<Bin>().HasIndex(b => b.Code);
            modelBuilder.Entity<Product>().HasIndex(p => p.SKU);
            modelBuilder.Entity<Product>().HasIndex(p => p.Barcode);
            modelBuilder.Entity<SerialNumber>().HasIndex(s => s.Serial);
            modelBuilder.Entity<LotNumber>().HasIndex(l => l.Lot);
            modelBuilder.Entity<WmsStockLedger>().HasIndex(l => new { l.ProductId, l.WarehouseId, l.PostedAt });
            modelBuilder.Entity<InventoryBalance>().HasIndex(b => new { b.ProductId, b.WarehouseId, b.BinId }).IsUnique();
            modelBuilder.Entity<WmsFifoLayer>().HasIndex(f => new { f.ProductId, f.WarehouseId, f.Exhausted });
            modelBuilder.Entity<PurchaseReceipt>().HasIndex(r => r.ReceiptNo).IsUnique();
            modelBuilder.Entity<Reservation>().HasIndex(r => new { r.ProductId, r.WarehouseId, r.Status });
            modelBuilder.Entity<StockCount>().HasIndex(c => c.CountNo).IsUnique();
            modelBuilder.Entity<WmsAdjustment>().HasIndex(a => a.AdjustmentNo).IsUnique();
            modelBuilder.Entity<IdempotencyKey>().HasIndex(k => k.Key).IsUnique();
            modelBuilder.Entity<DocumentSequence>().HasIndex(d => d.DocumentType).IsUnique();
            modelBuilder.Entity<Wave>().HasIndex(w => w.WaveNo).IsUnique();
            modelBuilder.Entity<WaveLine>().HasIndex(l => new { l.WaveId, l.ProductId });
            modelBuilder.Entity<Package>().HasIndex(p => p.PackageNo).IsUnique();
            modelBuilder.Entity<LoadingSheet>().HasIndex(l => l.LoadingSheetNo).IsUnique();
            modelBuilder.Entity<LoadingSheetPackage>().HasIndex(l => new { l.LoadingSheetId, l.PackageId });
            modelBuilder.Entity<ReturnReason>().HasIndex(r => r.Code).IsUnique();
            modelBuilder.Entity<ReturnHeader>().HasIndex(r => r.ReturnNo).IsUnique();
            modelBuilder.Entity<ReturnHeader>().HasIndex(r => new { r.WarehouseId, r.Status });
            modelBuilder.Entity<ReturnLine>().HasIndex(l => new { l.ReturnHeaderId, l.ProductId });
            modelBuilder.Entity<Driver>().HasIndex(d => d.Code).IsUnique();
            modelBuilder.Entity<Driver>().HasIndex(d => d.IsActive);
            modelBuilder.Entity<Vehicle>().HasIndex(v => v.RegistrationNumber).IsUnique();
            modelBuilder.Entity<Vehicle>().HasIndex(v => v.IsActive);
            modelBuilder.Entity<DeliveryConfirmation>().HasIndex(d => d.ConfirmationNo).IsUnique();
            modelBuilder.Entity<DeliveryConfirmation>().HasIndex(d => d.LoadingSheetId);
            modelBuilder.Entity<DeliveryConfirmation>().HasIndex(d => d.DriverId);
            modelBuilder.Entity<DeliveryConfirmation>().HasIndex(d => d.VehicleId);
            modelBuilder.Entity<DeliveryConfirmation>().HasIndex(d => d.RouteCode);
            modelBuilder.Entity<DeliveryConfirmation>().HasIndex(d => new { d.Status, d.CreatedAt });
            modelBuilder.Entity<DeliveryConfirmation>().HasIndex(d => new { d.ScheduledDeliveryDate, d.DriverId });
            modelBuilder.Entity<DeliveryLineConfirmation>().HasIndex(l => l.DeliveryConfirmationId);
            modelBuilder.Entity<DeliveryException>().HasIndex(e => new { e.DeliveryConfirmationId, e.Status });
            modelBuilder.Entity<PutawayRule>().HasIndex(r => new { r.WarehouseId, r.IsActive });
            modelBuilder.Entity<PutawayZoneAssignment>().HasIndex(z => z.ZoneId);
            modelBuilder.Entity<PutawayTaskLog>().HasIndex(t => new { t.PutawayTaskId, t.Status });

            // Ignore computed property (not stored in DB)
            modelBuilder.Entity<InventoryBalance>().Ignore(b => b.QtyAvailable);
            modelBuilder.Entity<StockCountLine>().Ignore(l => l.Variance);
            // Ignore alias properties on DocumentSequence (backed by DocumentType / LastNumber)
            modelBuilder.Entity<DocumentSequence>().Ignore(d => d.Code);
            modelBuilder.Entity<DocumentSequence>().Ignore(d => d.CurrentValue);
            modelBuilder.Entity<DocumentSequence>().Ignore(d => d.Increment);
            modelBuilder.Entity<DocumentSequence>().Ignore(d => d.Padding);
        }
    }
}