using System;
using System.Collections.Generic;
namespace ITEQ.Wms.Domain.Entities {

    // ============================================================
    // A. MASTER DATA — WAREHOUSE STRUCTURE
    // ============================================================
    public class Warehouse {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<Location> Locations { get; set; } = new List<Location>();
        public ICollection<Zone> Zones { get; set; } = new List<Zone>();
    }
    public class Zone {
        public Guid Id { get; set; }
        public Guid WarehouseId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ZoneType { get; set; }
        public ICollection<Aisle> Aisles { get; set; } = new List<Aisle>();
    }
    public class Aisle {
        public Guid Id { get; set; }
        public Guid ZoneId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ICollection<Rack> Racks { get; set; } = new List<Rack>();
    }
    public class Rack {
        public Guid Id { get; set; }
        public Guid AisleId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ICollection<Shelf> Shelves { get; set; } = new List<Shelf>();
    }
    public class Shelf {
        public Guid Id { get; set; }
        public Guid RackId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ICollection<Bin> Bins { get; set; } = new List<Bin>();
    }
    public class Location {
        public Guid Id { get; set; }
        public Guid WarehouseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<Bin> Bins { get; set; } = new List<Bin>();
    }
    public class Bin {
        public Guid Id { get; set; }
        public Guid LocationId { get; set; }
        public Guid? WarehouseId { get; set; }
        public Guid? ZoneId { get; set; }
        public Guid? AisleId { get; set; }
        public Guid? RackId { get; set; }
        public Guid? ShelfId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Shelf { get; set; } = string.Empty;
        public string Row { get; set; } = string.Empty;
        public string BinType { get; set; } = "Standard";
        public int SortOrder { get; set; }
        public decimal? CapacityQty { get; set; }
        public decimal? CapacityWeight { get; set; }
        public bool IsPickBin { get; set; }
        public bool IsBulkBin { get; set; }
        public bool IsFrozen { get; set; }
        public decimal MinQty { get; set; }
        public decimal? MaxQty { get; set; }
    }

    // ============================================================
    // A. MASTER DATA — PRODUCT
    // ============================================================
    public class Product {
        public Guid Id { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Uom { get; set; } = "EACH";
        public decimal Weight { get; set; }
        public decimal Volume { get; set; }
        public string SerialTrackingType { get; set; } = "None";
        public bool TrackLot { get; set; }
        public bool TrackSerial { get; set; }
        public bool IsActive { get; set; } = true;
        public decimal CostPrice { get; set; }
    }
    public class ProductUom {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public string Uom { get; set; } = string.Empty;
        public decimal ConversionFactor { get; set; } = 1;
        public bool IsBase { get; set; }
    }

    // ============================================================
    // B. INVENTORY CONTROL
    // ============================================================
    public class Inventory {
        public Guid Id { get; set; }
        public Guid BinId { get; set; }
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public ICollection<SerialNumber> Serials { get; set; } = new List<SerialNumber>();
        public ICollection<LotNumber> Lots { get; set; } = new List<LotNumber>();
    }
    public class SerialNumber {
        public Guid Id { get; set; }
        public Guid InventoryId { get; set; }
        public string Serial { get; set; } = string.Empty;
        public string? LotNo { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string Status { get; set; } = "Available";
    }
    public class LotNumber {
        public Guid Id { get; set; }
        public Guid InventoryId { get; set; }
        public string Lot { get; set; } = string.Empty;
        public DateTime ExpiryDate { get; set; }
        public decimal Qty { get; set; }
        public string Status { get; set; } = "Available";
    }
    public class InventoryTransaction {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid BinId { get; set; }
        public int Quantity { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string FIFOGroup { get; set; } = string.Empty;
    }
    public class WmsStockLedger {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid? BinId { get; set; }
        public string TxType { get; set; } = string.Empty;
        public decimal QtyIn { get; set; }
        public decimal QtyOut { get; set; }
        public decimal Balance { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalCost { get; set; }
        public string? Reference { get; set; }
        public string? LotNo { get; set; }
        public string? SerialNo { get; set; }
        public DateTime PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public Guid? DocumentId { get; set; }
    }
    public class InventoryBalance {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid? BinId { get; set; }
        public decimal QtyOnHand { get; set; }
        public decimal QtyReserved { get; set; }
        public decimal QtyAvailable => QtyOnHand - QtyReserved;
        public decimal AvgCost { get; set; }
        public DateTime LastUpdated { get; set; }
    }
    public class WmsFifoLayer {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid? BinId { get; set; }
        public DateTime ReceivedAt { get; set; }
        public string? LotNo { get; set; }
        public decimal QtyReceived { get; set; }
        public decimal QtyRemaining { get; set; }
        public decimal UnitCost { get; set; }
        public string ReceiptRef { get; set; } = string.Empty;
        public bool Exhausted { get; set; }
    }

    // ============================================================
    // C. INBOUND / RECEIVING
    // ============================================================
    public class PurchaseReceipt {
        public Guid Id { get; set; }
        public string ReceiptNo { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public Guid? SupplierId { get; set; }
        public string? SupplierRef { get; set; }
        public DateTime ReceiptDate { get; set; }
        public string Status { get; set; } = "Draft";
        public string? Notes { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? PostedAt { get; set; }
        public ICollection<PurchaseReceiptLine> Lines { get; set; } = new List<PurchaseReceiptLine>();
    }
    public class PurchaseReceiptLine {
        public Guid Id { get; set; }
        public Guid ReceiptId { get; set; }
        public Guid ProductId { get; set; }
        public string? Sku { get; set; }
        public string Uom { get; set; } = "EACH";
        public decimal QtyExpected { get; set; }
        public decimal QtyReceived { get; set; }
        public decimal UnitCost { get; set; }
        public string? LotNo { get; set; }
        public string? SerialNo { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public Guid? PutawayBinId { get; set; }
    }
    public class PutawayTask {
        public Guid Id { get; set; }
        public Guid ReceiptId { get; set; }
        public Guid ReceiptLineId { get; set; }
        public Guid ProductId { get; set; }
        public string? Sku { get; set; }
        public decimal Qty { get; set; }
        public string? LotNo { get; set; }
        public Guid? SuggestedBinId { get; set; }
        public Guid? ActualBinId { get; set; }
        public string Status { get; set; } = "Pending";
        public string? AssignedTo { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    // ============================================================
    // D. SALES ORDERS & RESERVATION (WMS-native)
    // ============================================================
    public class WmsSalesOrder {
        public Guid Id { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public Guid? ErpOrderId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid? CustomerId { get; set; }
        public string? CustomerRef { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? RequiredDate { get; set; }
        public string Status { get; set; } = "Open";
        public string? RouteCode { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public ICollection<WmsSalesOrderLine> Lines { get; set; } = new List<WmsSalesOrderLine>();
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
    public class WmsSalesOrderLine {
        public Guid Id { get; set; }
        public Guid SalesOrderId { get; set; }
        public Guid ProductId { get; set; }
        public string? Sku { get; set; }
        public string Uom { get; set; } = "EACH";
        public decimal QtyOrdered { get; set; }
        public decimal QtyReserved { get; set; }
        public decimal QtyPicked { get; set; }
        public decimal QtyPacked { get; set; }
        public decimal UnitPrice { get; set; }
    }
    public class Reservation {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid? BinId { get; set; }
        public Guid SalesOrderId { get; set; }
        public Guid? SalesOrderLineId { get; set; }
        public decimal QtyReserved { get; set; }
        public string? LotNo { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime ReservedAt { get; set; }
        public string ReservedBy { get; set; } = string.Empty;
    }

    // ============================================================
    // E. STOCK ACCURACY / CONTROL
    // ============================================================
    public class StockCount {
        public Guid Id { get; set; }
        public string CountNo { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public string CountType { get; set; } = "Cycle";
        public string Status { get; set; } = "Draft";
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }
        public DateTime? PostedAt { get; set; }
        public string? PostedBy { get; set; }
        public string? Notes { get; set; }
        public ICollection<StockCountLine> Lines { get; set; } = new List<StockCountLine>();
    }
    public class StockCountLine {
        public Guid Id { get; set; }
        public Guid StockCountId { get; set; }
        public Guid ProductId { get; set; }
        public string? Sku { get; set; }
        public Guid? BinId { get; set; }
        public string? LotNo { get; set; }
        public decimal QtyExpected { get; set; }
        public decimal? QtyActual { get; set; }
        public decimal Variance => (QtyActual ?? 0) - QtyExpected;
        public decimal UnitCost { get; set; }
        public bool IsPosted { get; set; }
    }
    public class WmsAdjustment {
        public Guid Id { get; set; }
        public string AdjustmentNo { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public Guid? StockCountId { get; set; }
        public ICollection<WmsAdjustmentLine> Lines { get; set; } = new List<WmsAdjustmentLine>();
    }
    public class WmsAdjustmentLine {
        public Guid Id { get; set; }
        public Guid AdjustmentId { get; set; }
        public Guid ProductId { get; set; }
        public string? Sku { get; set; }
        public Guid? BinId { get; set; }
        public string? LotNo { get; set; }
        public decimal QtyAdjust { get; set; }
        public decimal UnitCost { get; set; }
    }
    public class ReplenishmentTask {
        public Guid Id { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid ProductId { get; set; }
        public string? Sku { get; set; }
        public Guid FromBinId { get; set; }
        public Guid ToBinId { get; set; }
        public decimal QtyRequired { get; set; }
        public decimal? QtyMoved { get; set; }
        public string Status { get; set; } = "Pending";
        public string? AssignedTo { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? ConfirmedBy { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    // ============================================================
    // F. AUDIT / CONTROL
    // ============================================================
    public class WmsAuditLog {
        public Guid Id { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public Guid? EntityId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string PerformedBy { get; set; } = string.Empty;
        public DateTime PerformedAt { get; set; }
        public string? IpAddress { get; set; }
    }
    public class DocumentSequence {
        public Guid Id { get; set; }
        public string DocumentType { get; set; } = string.Empty;
        // Code is an alias for DocumentType — used by DocumentSequenceService
        public string Code { get => DocumentType; set => DocumentType = value; }
        public string Prefix { get; set; } = string.Empty;
        public int LastNumber { get; set; }
        // CurrentValue is an alias for LastNumber for service use
        public long CurrentValue { get => LastNumber; set => LastNumber = (int)value; }
        public int Increment { get; set; } = 1;
        public int Padding { get; set; } = 8;
        public string Format { get; set; } = "{prefix}{number:D6}";
    }
    public class IdempotencyKey {
        public Guid Id { get; set; }
        public string Key { get; set; } = string.Empty;
        public string OperationType { get; set; } = string.Empty;
        public Guid? ResultId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    // ============================================================
    // G. WAVE PICKING
    // ============================================================
    public class Wave {
        public Guid Id { get; set; }
        public string WaveNo { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? CriteriaJson { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? ReleasedAt { get; set; }
        public string? ReleasedBy { get; set; }
        public ICollection<WaveOrder> Orders { get; set; } = new List<WaveOrder>();
        public ICollection<WaveLine> Lines { get; set; } = new List<WaveLine>();
    }
    public class WaveOrder {
        public Guid Id { get; set; }
        public Guid WaveId { get; set; }
        public Guid OrderId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public Guid CustomerId { get; set; }
        public DateTime ShipDate { get; set; }
        public string? RouteCode { get; set; }
    }
    public class WaveLine {
        public Guid Id { get; set; }
        public Guid WaveId { get; set; }
        public Guid ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Uom { get; set; } = string.Empty;
        public decimal RequiredQty { get; set; }
        public decimal PickedQty { get; set; }
        public Guid? PreferredBinId { get; set; }
        public string? SortKey { get; set; }
        public string? LotNo { get; set; }
        public bool SerialControlled { get; set; }
        public ICollection<WaveAllocation> Allocations { get; set; } = new List<WaveAllocation>();
    }
    public class WaveAllocation {
        public Guid Id { get; set; }
        public Guid WaveLineId { get; set; }
        public Guid OrderId { get; set; }
        public Guid OrderLineId { get; set; }
        public decimal AllocQty { get; set; }
        public decimal PackedQty { get; set; }
    }
    public class WavePick {
        public Guid Id { get; set; }
        public Guid WaveId { get; set; }
        public Guid PickerUserId { get; set; }
        public DateTime PickedAt { get; set; }
        public Guid BinId { get; set; }
        public Guid ProductId { get; set; }
        public decimal Qty { get; set; }
        public string? LotNo { get; set; }
        public string? SerialNo { get; set; }
    }

    // ============================================================
    // H. PACKING
    // ============================================================
    public class Package {
        public Guid Id { get; set; }
        public string PackageNo { get; set; } = string.Empty;
        public Guid WaveId { get; set; }
        public Guid OrderId { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal? Weight { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public ICollection<PackageLine> Lines { get; set; } = new List<PackageLine>();
    }
    public class PackageLine {
        public Guid Id { get; set; }
        public Guid PackageId { get; set; }
        public Guid ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public string? LotNo { get; set; }
        public string? SerialNo { get; set; }
    }

    // ============================================================
    // I. LOADING SHEET
    // ============================================================
    public class LoadingSheet {
        public Guid Id { get; set; }
        public string LoadingSheetNo { get; set; } = string.Empty;
        public Guid? WaveId { get; set; }
        public string? RouteCode { get; set; }
        public string? VehicleRef { get; set; }
        public string? DriverName { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? DispatchedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public ICollection<LoadingSheetOrder> Orders { get; set; } = new List<LoadingSheetOrder>();
        public ICollection<LoadingSheetPackage> Packages { get; set; } = new List<LoadingSheetPackage>();
    }
    public class LoadingSheetOrder {
        public Guid Id { get; set; }
        public Guid LoadingSheetId { get; set; }
        public Guid OrderId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public Guid CustomerId { get; set; }
        public int TotalPackages { get; set; }
        public decimal TotalQty { get; set; }
        public decimal TotalWeight { get; set; }
    }
    public class LoadingSheetPackage {
        public Guid Id { get; set; }
        public Guid LoadingSheetId { get; set; }
        public Guid PackageId { get; set; }
        public string PackageNo { get; set; } = string.Empty;
        public DateTime? LoadedAt { get; set; }
        public string? LoadedBy { get; set; }
    }

    // ============================================================
    // J. RETURNS MANAGEMENT (Phase 2B)
    // ============================================================
    public class ReturnReason {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty; // e.g., "DAMAGED", "DEFECTIVE", "CUSTOMER_RETURN"
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class ReturnHeader {
        public Guid Id { get; set; }
        public string ReturnNo { get; set; } = string.Empty; // Generated from DocumentSequence
        public Guid WarehouseId { get; set; }
        public Guid? SalesOrderId { get; set; } // For customer returns
        public Guid? PurchaseReceiptId { get; set; } // For supplier defects
        public DateTime CreatedAt { get; set; }
        public string ReturnType { get; set; } = string.Empty; // CUSTOMER_RETURN, SUPPLIER_DEFECT, SUPPLIER_REPLACEMENT
        public string ReturnReason { get; set; } = string.Empty;
        public string Status { get; set; } = "DRAFT"; // Draft → Posted → Received
        public string? Notes { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public ICollection<ReturnLine> Lines { get; set; } = new List<ReturnLine>();
        public ICollection<ReturnAuditLog> AuditLogs { get; set; } = new List<ReturnAuditLog>();
    }

    public class ReturnLine {
        public Guid Id { get; set; }
        public Guid ReturnHeaderId { get; set; }
        public Guid ProductId { get; set; }
        public decimal QtyExpected { get; set; }
        public decimal QtyReceived { get; set; } = 0;
        public string? LotNo { get; set; }
        public string? SerialNo { get; set; }
        public string Condition { get; set; } = string.Empty; // Good, Damaged, Defective
        public string? Notes { get; set; }
        public ICollection<ReturnReceiptLine> ReceiptLines { get; set; } = new List<ReturnReceiptLine>();
    }

    public class ReturnReceiptLine {
        public Guid Id { get; set; }
        public Guid ReturnLineId { get; set; }
        public Guid BinId { get; set; } // Where returned item goes
        public decimal QtyReceived { get; set; }
        public DateTime ReceivedAt { get; set; }
        public string? ReceivedBy { get; set; }
    }

    public class ReturnAuditLog {
        public Guid Id { get; set; }
        public Guid ReturnHeaderId { get; set; }
        public string Action { get; set; } = string.Empty; // Created, Posted, Received, Rejected
        public string PerformedBy { get; set; } = string.Empty;
        public DateTime PerformedAt { get; set; }
        public string? Notes { get; set; }
    }

    // ============================================================
    // J. DRIVER & VEHICLE MASTER DATA (Phase 3B)
    // ============================================================
    public class Driver {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty; // Driver ID
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName => $"{FirstName} {LastName}";
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? LicenseNumber { get; set; }
        public DateTime? LicenseExpiryDate { get; set; }
        public string Status { get; set; } = "ACTIVE"; // ACTIVE, INACTIVE, SUSPENDED
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? DeactivatedAt { get; set; }

        // Relationships
        public ICollection<DeliveryConfirmation> DeliveryConfirmations { get; set; } = new List<DeliveryConfirmation>();
    }

    public class Vehicle {
        public Guid Id { get; set; }
        public string RegistrationNumber { get; set; } = string.Empty; // License plate
        public string? Make { get; set; } // e.g., Toyota
        public string? Model { get; set; } // e.g., Hiace
        public string? Color { get; set; }
        public decimal? CapacityKg { get; set; } // Vehicle weight capacity
        public int? CapacityUnits { get; set; } // Max number of packages
        public string Status { get; set; } = "ACTIVE"; // ACTIVE, MAINTENANCE, INACTIVE
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? DeactivatedAt { get; set; }

        // Relationships
        public ICollection<DeliveryConfirmation> DeliveryConfirmations { get; set; } = new List<DeliveryConfirmation>();
    }

    // ============================================================
    // K. DELIVERY CONFIRMATION & PROOF OF DELIVERY (Phase 3A+B)
    // ============================================================
    public class DeliveryConfirmation {
        public Guid Id { get; set; }
        public Guid LoadingSheetId { get; set; }
        public string ConfirmationNo { get; set; } = string.Empty; // Generated: DC-YYYYMMDD-NNNN
        public string Status { get; set; } = "PENDING"; // PENDING, CONFIRMED, PARTIAL, REFUSED, RESCHEDULED, EXCEPTION
        public DateTime? ConfirmedAt { get; set; }
        public string? ConfirmedBy { get; set; } // Customer/receiver name
        public string? SignatureData { get; set; } // Base64 encoded signature
        public string? PhotoUrl { get; set; } // Photo evidence of delivery
        public decimal QtyDelivered { get; set; } // Total qty actually delivered
        public decimal QtyExpected { get; set; } // Total qty expected
        public string? DeliveryNotes { get; set; }
        public string? CustomerDeliveryAddress { get; set; }
        public DateTime? DeliveryDateTime { get; set; }
        public string? DeliveryCoordinates { get; set; } // Lat,Long for geolocation

        // Driver & Route Assignment (New - Phase 3B)
        public Guid? DriverId { get; set; } // Reference to Driver
        public Guid? VehicleId { get; set; } // Reference to Vehicle
        public string? RouteCode { get; set; } // From LoadingSheet.RouteCode
        public DateTime? ScheduledDeliveryDate { get; set; } // Planned delivery date
        public string? DeliveryMode { get; set; } = "BY_LOADSHEET"; // BY_LOADSHEET | BY_ROUTE | BY_DRIVER

        // Exception tracking
        public string? ExceptionCode { get; set; } // PARTIAL_DELIVERY, REFUSED, RESCHEDULED, DAMAGED_IN_TRANSIT
        public string? ExceptionReason { get; set; }
        public DateTime? ExceptionAt { get; set; }
        public string? ExceptionHandledBy { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }

        // Relationships
        public LoadingSheet? LoadingSheet { get; set; }
        public Driver? Driver { get; set; }
        public Vehicle? Vehicle { get; set; }
        public ICollection<DeliveryException> Exceptions { get; set; } = new List<DeliveryException>();
        public ICollection<DeliveryLineConfirmation> LineConfirmations { get; set; } = new List<DeliveryLineConfirmation>();
    }

    public class DeliveryLineConfirmation {
        public Guid Id { get; set; }
        public Guid DeliveryConfirmationId { get; set; }
        public Guid PackageLineId { get; set; }
        public decimal QtyExpected { get; set; }
        public decimal QtyDelivered { get; set; }
        public string? Condition { get; set; } // Good, Damaged, Missing
        public string? Notes { get; set; }

        // Relationships
        public DeliveryConfirmation? DeliveryConfirmation { get; set; }
    }

    public class DeliveryException {
        public Guid Id { get; set; }
        public Guid DeliveryConfirmationId { get; set; }
        public string ExceptionCode { get; set; } = string.Empty; // PARTIAL_DELIVERY, REFUSED, DAMAGED, MISSING_ITEM
        public string Description { get; set; } = string.Empty;
        public decimal? QtyAffected { get; set; } // For partial/missing items
        public string? ResolutionRequired { get; set; } // CREDIT_MEMO, RESHIPPING, MANUAL_REVIEW
        public string Status { get; set; } = "OPEN"; // OPEN, RESOLVED, PENDING_MANUAL_REVIEW
        public DateTime ReportedAt { get; set; }
        public string? ResolvedAt { get; set; }
        public string? Notes { get; set; }

        // Relationships
        public DeliveryConfirmation? DeliveryConfirmation { get; set; }
    }

    // ============================================================
    // K. PUTAWAY AUTOMATION (Phase 2B)
    // ============================================================
    public class PutawayRule {
        public Guid Id { get; set; }
        public Guid WarehouseId { get; set; }
        public int Priority { get; set; } = 50; // 1-100, highest first
        public string RuleName { get; set; } = string.Empty; // e.g., "Fast Moving to Pick Zone"
        public string Condition { get; set; } = string.Empty; // JSON: {"ProductType":"*","ZoneType":"FastMoving"}
        public Guid SuggestedZoneId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? DeactivatedAt { get; set; }
    }

    public class PutawayZoneAssignment {
        public Guid Id { get; set; }
        public Guid ZoneId { get; set; }
        public Guid? RackId { get; set; } // Nullable for zone-level assignments
        public string Purpose { get; set; } = string.Empty; // PickZone, BulkStorage, Returns, Quarantine
        public int CapacityPercent { get; set; } = 80; // Fill to 80% before overflow
        public int Priority { get; set; } = 50; // For overflow routing (1-100)
        public bool IsActive { get; set; } = true;
    }

    public class PutawayTaskLog {
        public Guid Id { get; set; }
        public Guid PutawayTaskId { get; set; }
        public Guid SuggestedBinId { get; set; }
        public Guid? ActualBinId { get; set; } // Null until completed
        public string Status { get; set; } = "PENDING"; // Pending, Assigned, Completed
        public DateTime AssignedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? CompletedBy { get; set; }
        public string? Notes { get; set; }
    }
}