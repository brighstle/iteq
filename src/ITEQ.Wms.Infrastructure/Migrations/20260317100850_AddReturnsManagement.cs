using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITEQ.Wms.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnsManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wms_adjustments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AdjustmentNo = table.Column<string>(type: "text", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StockCountId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_adjustments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_audit_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "text", nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "text", nullable: false),
                    OldValue = table.Column<string>(type: "text", nullable: true),
                    NewValue = table.Column<string>(type: "text", nullable: true),
                    PerformedBy = table.Column<string>(type: "text", nullable: false),
                    PerformedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_audit_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_document_sequences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    Prefix = table.Column<string>(type: "text", nullable: false),
                    LastNumber = table.Column<int>(type: "integer", nullable: false),
                    Format = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_document_sequences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_fifo_layers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    QtyReceived = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyRemaining = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric", nullable: false),
                    ReceiptRef = table.Column<string>(type: "text", nullable: false),
                    Exhausted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_fifo_layers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_idempotency_keys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "text", nullable: false),
                    OperationType = table.Column<string>(type: "text", nullable: false),
                    ResultId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_idempotency_keys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_inventories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_inventories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_inventory_balances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: true),
                    QtyOnHand = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyReserved = table.Column<decimal>(type: "numeric", nullable: false),
                    AvgCost = table.Column<decimal>(type: "numeric", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_inventory_balances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_inventory_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    TransactionType = table.Column<string>(type: "text", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FIFOGroup = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_inventory_transactions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_loading_sheets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoadingSheetNo = table.Column<string>(type: "text", nullable: false),
                    WaveId = table.Column<Guid>(type: "uuid", nullable: true),
                    RouteCode = table.Column<string>(type: "text", nullable: true),
                    VehicleRef = table.Column<string>(type: "text", nullable: true),
                    DriverName = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    DispatchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_loading_sheets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageNo = table.Column<string>(type: "text", nullable: false),
                    WaveId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Weight = table.Column<decimal>(type: "numeric", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_packages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_product_uoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Uom = table.Column<string>(type: "text", nullable: false),
                    ConversionFactor = table.Column<decimal>(type: "numeric", nullable: false),
                    IsBase = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_product_uoms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SKU = table.Column<string>(type: "text", nullable: false),
                    Barcode = table.Column<string>(type: "text", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Uom = table.Column<string>(type: "text", nullable: false),
                    Weight = table.Column<decimal>(type: "numeric", nullable: false),
                    Volume = table.Column<decimal>(type: "numeric", nullable: false),
                    SerialTrackingType = table.Column<string>(type: "text", nullable: false),
                    TrackLot = table.Column<bool>(type: "boolean", nullable: false),
                    TrackSerial = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CostPrice = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_purchase_receipts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptNo = table.Column<string>(type: "text", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierRef = table.Column<string>(type: "text", nullable: true),
                    ReceiptDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_purchase_receipts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_putaway_rules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    RuleName = table.Column<string>(type: "text", nullable: false),
                    Condition = table.Column<string>(type: "text", nullable: false),
                    SuggestedZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeactivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_putaway_rules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_putaway_task_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PutawayTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    SuggestedBinId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActualBinId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedBy = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_putaway_task_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_putaway_tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    Qty = table.Column<decimal>(type: "numeric", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    SuggestedBinId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActualBinId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AssignedTo = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_putaway_tasks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_putaway_zone_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    RackId = table.Column<Guid>(type: "uuid", nullable: true),
                    Purpose = table.Column<string>(type: "text", nullable: false),
                    CapacityPercent = table.Column<int>(type: "integer", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_putaway_zone_assignments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_replenishment_tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    FromBinId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToBinId = table.Column<Guid>(type: "uuid", nullable: false),
                    QtyRequired = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyMoved = table.Column<decimal>(type: "numeric", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AssignedTo = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmedBy = table.Column<string>(type: "text", nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_replenishment_tasks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_return_headers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnNo = table.Column<string>(type: "text", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    SalesOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    PurchaseReceiptId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReturnType = table.Column<string>(type: "text", nullable: false),
                    ReturnReason = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_return_headers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_return_reasons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_return_reasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_sales_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderNo = table.Column<string>(type: "text", nullable: false),
                    ErpOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerRef = table.Column<string>(type: "text", nullable: true),
                    OrderDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RequiredDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    RouteCode = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_sales_orders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_stock_counts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CountNo = table.Column<string>(type: "text", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    CountType = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_stock_counts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_stock_ledger",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: true),
                    TxType = table.Column<string>(type: "text", nullable: false),
                    QtyIn = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyOut = table.Column<decimal>(type: "numeric", nullable: false),
                    Balance = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric", nullable: false),
                    TotalCost = table.Column<decimal>(type: "numeric", nullable: false),
                    Reference = table.Column<string>(type: "text", nullable: true),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    SerialNo = table.Column<string>(type: "text", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PostedBy = table.Column<string>(type: "text", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_stock_ledger", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_warehouses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Address = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_warehouses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_wave_picks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WaveId = table.Column<Guid>(type: "uuid", nullable: false),
                    PickerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PickedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    SerialNo = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_wave_picks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_waves",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WaveNo = table.Column<string>(type: "text", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CriteriaJson = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    ReleasedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReleasedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_waves", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_adjustment_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AdjustmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    BinId = table.Column<Guid>(type: "uuid", nullable: true),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    QtyAdjust = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric", nullable: false),
                    WmsAdjustmentId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_adjustment_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_adjustment_lines_wms_adjustments_WmsAdjustmentId",
                        column: x => x.WmsAdjustmentId,
                        principalTable: "wms_adjustments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "wms_lot_numbers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Lot = table.Column<string>(type: "text", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_lot_numbers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_lot_numbers_wms_inventories_InventoryId",
                        column: x => x.InventoryId,
                        principalTable: "wms_inventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_serial_numbers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Serial = table.Column<string>(type: "text", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    ExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_serial_numbers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_serial_numbers_wms_inventories_InventoryId",
                        column: x => x.InventoryId,
                        principalTable: "wms_inventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_loading_sheet_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoadingSheetId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderNo = table.Column<string>(type: "text", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    TotalPackages = table.Column<int>(type: "integer", nullable: false),
                    TotalQty = table.Column<decimal>(type: "numeric", nullable: false),
                    TotalWeight = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_loading_sheet_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_loading_sheet_orders_wms_loading_sheets_LoadingSheetId",
                        column: x => x.LoadingSheetId,
                        principalTable: "wms_loading_sheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_loading_sheet_packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoadingSheetId = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageNo = table.Column<string>(type: "text", nullable: false),
                    LoadedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LoadedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_loading_sheet_packages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_loading_sheet_packages_wms_loading_sheets_LoadingSheetId",
                        column: x => x.LoadingSheetId,
                        principalTable: "wms_loading_sheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_package_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    SerialNo = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_package_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_package_lines_wms_packages_PackageId",
                        column: x => x.PackageId,
                        principalTable: "wms_packages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_purchase_receipt_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    Uom = table.Column<string>(type: "text", nullable: false),
                    QtyExpected = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyReceived = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    SerialNo = table.Column<string>(type: "text", nullable: true),
                    ExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PutawayBinId = table.Column<Guid>(type: "uuid", nullable: true),
                    PurchaseReceiptId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_purchase_receipt_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_purchase_receipt_lines_wms_purchase_receipts_PurchaseRe~",
                        column: x => x.PurchaseReceiptId,
                        principalTable: "wms_purchase_receipts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "wms_return_audit_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnHeaderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "text", nullable: false),
                    PerformedBy = table.Column<string>(type: "text", nullable: false),
                    PerformedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_return_audit_logs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_return_audit_logs_wms_return_headers_ReturnHeaderId",
                        column: x => x.ReturnHeaderId,
                        principalTable: "wms_return_headers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_return_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnHeaderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    QtyExpected = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyReceived = table.Column<decimal>(type: "numeric", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    SerialNo = table.Column<string>(type: "text", nullable: true),
                    Condition = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_return_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_return_lines_wms_return_headers_ReturnHeaderId",
                        column: x => x.ReturnHeaderId,
                        principalTable: "wms_return_headers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_reservations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: true),
                    SalesOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    SalesOrderLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    QtyReserved = table.Column<decimal>(type: "numeric", nullable: false),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ReservedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReservedBy = table.Column<string>(type: "text", nullable: false),
                    WmsSalesOrderId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_reservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_reservations_wms_sales_orders_WmsSalesOrderId",
                        column: x => x.WmsSalesOrderId,
                        principalTable: "wms_sales_orders",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "wms_sales_order_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SalesOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    Uom = table.Column<string>(type: "text", nullable: false),
                    QtyOrdered = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyReserved = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyPicked = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyPacked = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric", nullable: false),
                    WmsSalesOrderId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_sales_order_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_sales_order_lines_wms_sales_orders_WmsSalesOrderId",
                        column: x => x.WmsSalesOrderId,
                        principalTable: "wms_sales_orders",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "wms_stock_count_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockCountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    BinId = table.Column<Guid>(type: "uuid", nullable: true),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    QtyExpected = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyActual = table.Column<decimal>(type: "numeric", nullable: true),
                    UnitCost = table.Column<decimal>(type: "numeric", nullable: false),
                    IsPosted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_stock_count_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_stock_count_lines_wms_stock_counts_StockCountId",
                        column: x => x.StockCountId,
                        principalTable: "wms_stock_counts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_locations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_locations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_locations_wms_warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "wms_warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_zones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    ZoneType = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_zones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_zones_wms_warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "wms_warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_wave_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WaveId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: false),
                    Uom = table.Column<string>(type: "text", nullable: false),
                    RequiredQty = table.Column<decimal>(type: "numeric", nullable: false),
                    PickedQty = table.Column<decimal>(type: "numeric", nullable: false),
                    PreferredBinId = table.Column<Guid>(type: "uuid", nullable: true),
                    SortKey = table.Column<string>(type: "text", nullable: true),
                    LotNo = table.Column<string>(type: "text", nullable: true),
                    SerialControlled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_wave_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_wave_lines_wms_waves_WaveId",
                        column: x => x.WaveId,
                        principalTable: "wms_waves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_wave_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WaveId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderNo = table.Column<string>(type: "text", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShipDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RouteCode = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_wave_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_wave_orders_wms_waves_WaveId",
                        column: x => x.WaveId,
                        principalTable: "wms_waves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_return_receipt_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    BinId = table.Column<Guid>(type: "uuid", nullable: false),
                    QtyReceived = table.Column<decimal>(type: "numeric", nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReceivedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_return_receipt_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_return_receipt_lines_wms_return_lines_ReturnLineId",
                        column: x => x.ReturnLineId,
                        principalTable: "wms_return_lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_aisles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_aisles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_aisles_wms_zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "wms_zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_wave_allocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WaveLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    AllocQty = table.Column<decimal>(type: "numeric", nullable: false),
                    PackedQty = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_wave_allocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_wave_allocations_wms_wave_lines_WaveLineId",
                        column: x => x.WaveLineId,
                        principalTable: "wms_wave_lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_racks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AisleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_racks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_racks_wms_aisles_AisleId",
                        column: x => x.AisleId,
                        principalTable: "wms_aisles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_shelves",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RackId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_shelves", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_shelves_wms_racks_RackId",
                        column: x => x.RackId,
                        principalTable: "wms_racks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_bins",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: true),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: true),
                    AisleId = table.Column<Guid>(type: "uuid", nullable: true),
                    RackId = table.Column<Guid>(type: "uuid", nullable: true),
                    ShelfId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Shelf = table.Column<string>(type: "text", nullable: false),
                    Row = table.Column<string>(type: "text", nullable: false),
                    BinType = table.Column<string>(type: "text", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CapacityQty = table.Column<decimal>(type: "numeric", nullable: true),
                    CapacityWeight = table.Column<decimal>(type: "numeric", nullable: true),
                    IsPickBin = table.Column<bool>(type: "boolean", nullable: false),
                    IsBulkBin = table.Column<bool>(type: "boolean", nullable: false),
                    IsFrozen = table.Column<bool>(type: "boolean", nullable: false),
                    MinQty = table.Column<decimal>(type: "numeric", nullable: false),
                    MaxQty = table.Column<decimal>(type: "numeric", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_bins", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_bins_wms_locations_LocationId",
                        column: x => x.LocationId,
                        principalTable: "wms_locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_wms_bins_wms_shelves_ShelfId",
                        column: x => x.ShelfId,
                        principalTable: "wms_shelves",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_wms_adjustment_lines_WmsAdjustmentId",
                table: "wms_adjustment_lines",
                column: "WmsAdjustmentId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_adjustments_AdjustmentNo",
                table: "wms_adjustments",
                column: "AdjustmentNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_aisles_ZoneId",
                table: "wms_aisles",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_bins_Code",
                table: "wms_bins",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_wms_bins_LocationId",
                table: "wms_bins",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_bins_ShelfId",
                table: "wms_bins",
                column: "ShelfId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_document_sequences_DocumentType",
                table: "wms_document_sequences",
                column: "DocumentType",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_fifo_layers_ProductId_WarehouseId_Exhausted",
                table: "wms_fifo_layers",
                columns: new[] { "ProductId", "WarehouseId", "Exhausted" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_idempotency_keys_Key",
                table: "wms_idempotency_keys",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_inventory_balances_ProductId_WarehouseId_BinId",
                table: "wms_inventory_balances",
                columns: new[] { "ProductId", "WarehouseId", "BinId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_loading_sheet_orders_LoadingSheetId",
                table: "wms_loading_sheet_orders",
                column: "LoadingSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_loading_sheet_packages_LoadingSheetId_PackageId",
                table: "wms_loading_sheet_packages",
                columns: new[] { "LoadingSheetId", "PackageId" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_loading_sheets_LoadingSheetNo",
                table: "wms_loading_sheets",
                column: "LoadingSheetNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_locations_WarehouseId",
                table: "wms_locations",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_lot_numbers_InventoryId",
                table: "wms_lot_numbers",
                column: "InventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_lot_numbers_Lot",
                table: "wms_lot_numbers",
                column: "Lot");

            migrationBuilder.CreateIndex(
                name: "IX_wms_package_lines_PackageId",
                table: "wms_package_lines",
                column: "PackageId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_packages_PackageNo",
                table: "wms_packages",
                column: "PackageNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_products_Barcode",
                table: "wms_products",
                column: "Barcode");

            migrationBuilder.CreateIndex(
                name: "IX_wms_products_SKU",
                table: "wms_products",
                column: "SKU");

            migrationBuilder.CreateIndex(
                name: "IX_wms_purchase_receipt_lines_PurchaseReceiptId",
                table: "wms_purchase_receipt_lines",
                column: "PurchaseReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_purchase_receipts_ReceiptNo",
                table: "wms_purchase_receipts",
                column: "ReceiptNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_putaway_rules_WarehouseId_IsActive",
                table: "wms_putaway_rules",
                columns: new[] { "WarehouseId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_putaway_task_logs_PutawayTaskId_Status",
                table: "wms_putaway_task_logs",
                columns: new[] { "PutawayTaskId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_putaway_zone_assignments_ZoneId",
                table: "wms_putaway_zone_assignments",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_racks_AisleId",
                table: "wms_racks",
                column: "AisleId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_reservations_ProductId_WarehouseId_Status",
                table: "wms_reservations",
                columns: new[] { "ProductId", "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_reservations_WmsSalesOrderId",
                table: "wms_reservations",
                column: "WmsSalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_return_audit_logs_ReturnHeaderId",
                table: "wms_return_audit_logs",
                column: "ReturnHeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_return_headers_ReturnNo",
                table: "wms_return_headers",
                column: "ReturnNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_return_headers_WarehouseId_Status",
                table: "wms_return_headers",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_return_lines_ReturnHeaderId_ProductId",
                table: "wms_return_lines",
                columns: new[] { "ReturnHeaderId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_return_reasons_Code",
                table: "wms_return_reasons",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_return_receipt_lines_ReturnLineId",
                table: "wms_return_receipt_lines",
                column: "ReturnLineId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_sales_order_lines_WmsSalesOrderId",
                table: "wms_sales_order_lines",
                column: "WmsSalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_serial_numbers_InventoryId",
                table: "wms_serial_numbers",
                column: "InventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_serial_numbers_Serial",
                table: "wms_serial_numbers",
                column: "Serial");

            migrationBuilder.CreateIndex(
                name: "IX_wms_shelves_RackId",
                table: "wms_shelves",
                column: "RackId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_stock_count_lines_StockCountId",
                table: "wms_stock_count_lines",
                column: "StockCountId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_stock_counts_CountNo",
                table: "wms_stock_counts",
                column: "CountNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_stock_ledger_ProductId_WarehouseId_PostedAt",
                table: "wms_stock_ledger",
                columns: new[] { "ProductId", "WarehouseId", "PostedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_wave_allocations_WaveLineId",
                table: "wms_wave_allocations",
                column: "WaveLineId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_wave_lines_WaveId_ProductId",
                table: "wms_wave_lines",
                columns: new[] { "WaveId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_wave_orders_WaveId",
                table: "wms_wave_orders",
                column: "WaveId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_waves_WaveNo",
                table: "wms_waves",
                column: "WaveNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_zones_WarehouseId",
                table: "wms_zones",
                column: "WarehouseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wms_adjustment_lines");

            migrationBuilder.DropTable(
                name: "wms_audit_logs");

            migrationBuilder.DropTable(
                name: "wms_bins");

            migrationBuilder.DropTable(
                name: "wms_document_sequences");

            migrationBuilder.DropTable(
                name: "wms_fifo_layers");

            migrationBuilder.DropTable(
                name: "wms_idempotency_keys");

            migrationBuilder.DropTable(
                name: "wms_inventory_balances");

            migrationBuilder.DropTable(
                name: "wms_inventory_transactions");

            migrationBuilder.DropTable(
                name: "wms_loading_sheet_orders");

            migrationBuilder.DropTable(
                name: "wms_loading_sheet_packages");

            migrationBuilder.DropTable(
                name: "wms_lot_numbers");

            migrationBuilder.DropTable(
                name: "wms_package_lines");

            migrationBuilder.DropTable(
                name: "wms_product_uoms");

            migrationBuilder.DropTable(
                name: "wms_products");

            migrationBuilder.DropTable(
                name: "wms_purchase_receipt_lines");

            migrationBuilder.DropTable(
                name: "wms_putaway_rules");

            migrationBuilder.DropTable(
                name: "wms_putaway_task_logs");

            migrationBuilder.DropTable(
                name: "wms_putaway_tasks");

            migrationBuilder.DropTable(
                name: "wms_putaway_zone_assignments");

            migrationBuilder.DropTable(
                name: "wms_replenishment_tasks");

            migrationBuilder.DropTable(
                name: "wms_reservations");

            migrationBuilder.DropTable(
                name: "wms_return_audit_logs");

            migrationBuilder.DropTable(
                name: "wms_return_reasons");

            migrationBuilder.DropTable(
                name: "wms_return_receipt_lines");

            migrationBuilder.DropTable(
                name: "wms_sales_order_lines");

            migrationBuilder.DropTable(
                name: "wms_serial_numbers");

            migrationBuilder.DropTable(
                name: "wms_stock_count_lines");

            migrationBuilder.DropTable(
                name: "wms_stock_ledger");

            migrationBuilder.DropTable(
                name: "wms_wave_allocations");

            migrationBuilder.DropTable(
                name: "wms_wave_orders");

            migrationBuilder.DropTable(
                name: "wms_wave_picks");

            migrationBuilder.DropTable(
                name: "wms_adjustments");

            migrationBuilder.DropTable(
                name: "wms_locations");

            migrationBuilder.DropTable(
                name: "wms_shelves");

            migrationBuilder.DropTable(
                name: "wms_loading_sheets");

            migrationBuilder.DropTable(
                name: "wms_packages");

            migrationBuilder.DropTable(
                name: "wms_purchase_receipts");

            migrationBuilder.DropTable(
                name: "wms_return_lines");

            migrationBuilder.DropTable(
                name: "wms_sales_orders");

            migrationBuilder.DropTable(
                name: "wms_inventories");

            migrationBuilder.DropTable(
                name: "wms_stock_counts");

            migrationBuilder.DropTable(
                name: "wms_wave_lines");

            migrationBuilder.DropTable(
                name: "wms_racks");

            migrationBuilder.DropTable(
                name: "wms_return_headers");

            migrationBuilder.DropTable(
                name: "wms_waves");

            migrationBuilder.DropTable(
                name: "wms_aisles");

            migrationBuilder.DropTable(
                name: "wms_zones");

            migrationBuilder.DropTable(
                name: "wms_warehouses");
        }
    }
}
