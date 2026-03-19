using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ITEQ.Wms.Infrastructure.Migrations
{
    /// <summary>
    /// Adds the full professional WMS schema.
    /// All creates use IF NOT EXISTS so they are safe to re-run.
    /// </summary>
    public partial class WmsFullSchema : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---- WAREHOUSE STRUCTURE ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_warehouses (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""Code"" varchar(32) NOT NULL DEFAULT '',
    ""Name"" varchar(128) NOT NULL DEFAULT '',
    ""Address"" text NULL,
    ""IsActive"" boolean NOT NULL DEFAULT true,
    CONSTRAINT ""PK_wms_warehouses"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_wms_warehouses_Code"" ON wms_warehouses(""Code"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_zones (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""WarehouseId"" uuid NOT NULL,
    ""Code"" varchar(32) NOT NULL DEFAULT '',
    ""Name"" varchar(128) NOT NULL DEFAULT '',
    ""ZoneType"" varchar(32) NULL,
    CONSTRAINT ""PK_wms_zones"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_zones_WarehouseId"" ON wms_zones(""WarehouseId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_aisles (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ZoneId"" uuid NOT NULL,
    ""Code"" varchar(32) NOT NULL DEFAULT '',
    ""Name"" varchar(128) NOT NULL DEFAULT '',
    CONSTRAINT ""PK_wms_aisles"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_aisles_ZoneId"" ON wms_aisles(""ZoneId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_racks (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""AisleId"" uuid NOT NULL,
    ""Code"" varchar(32) NOT NULL DEFAULT '',
    ""Name"" varchar(128) NOT NULL DEFAULT '',
    CONSTRAINT ""PK_wms_racks"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_racks_AisleId"" ON wms_racks(""AisleId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_shelves (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""RackId"" uuid NOT NULL,
    ""Code"" varchar(32) NOT NULL DEFAULT '',
    ""Name"" varchar(128) NOT NULL DEFAULT '',
    CONSTRAINT ""PK_wms_shelves"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_shelves_RackId"" ON wms_shelves(""RackId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_locations (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""WarehouseId"" uuid NOT NULL,
    ""Name"" varchar(128) NOT NULL DEFAULT '',
    CONSTRAINT ""PK_wms_locations"" PRIMARY KEY (""Id"")
);");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_bins (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""LocationId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000',
    ""WarehouseId"" uuid NULL,
    ""ZoneId"" uuid NULL,
    ""AisleId"" uuid NULL,
    ""RackId"" uuid NULL,
    ""ShelfId"" uuid NULL,
    ""Code"" varchar(64) NOT NULL DEFAULT '',
    ""Shelf"" varchar(32) NOT NULL DEFAULT '',
    ""Row"" varchar(32) NOT NULL DEFAULT '',
    ""BinType"" varchar(32) NOT NULL DEFAULT 'Standard',
    ""SortOrder"" int NOT NULL DEFAULT 0,
    ""CapacityQty"" numeric(18,4) NULL,
    ""CapacityWeight"" numeric(18,4) NULL,
    ""IsPickBin"" boolean NOT NULL DEFAULT false,
    ""IsBulkBin"" boolean NOT NULL DEFAULT false,
    ""IsFrozen"" boolean NOT NULL DEFAULT false,
    CONSTRAINT ""PK_wms_bins"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_bins_Code"" ON wms_bins(""Code"");
CREATE INDEX IF NOT EXISTS ""IX_wms_bins_WarehouseId"" ON wms_bins(""WarehouseId"");");

            // ---- PRODUCT ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_products (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""SKU"" varchar(64) NOT NULL DEFAULT '',
    ""Barcode"" varchar(64) NULL,
    ""Name"" varchar(256) NOT NULL DEFAULT '',
    ""Uom"" varchar(16) NOT NULL DEFAULT 'EACH',
    ""Weight"" numeric(18,4) NOT NULL DEFAULT 0,
    ""Volume"" numeric(18,4) NOT NULL DEFAULT 0,
    ""SerialTrackingType"" varchar(16) NOT NULL DEFAULT 'None',
    ""TrackLot"" boolean NOT NULL DEFAULT false,
    ""TrackSerial"" boolean NOT NULL DEFAULT false,
    ""IsActive"" boolean NOT NULL DEFAULT true,
    ""CostPrice"" numeric(18,4) NOT NULL DEFAULT 0,
    CONSTRAINT ""PK_wms_products"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_products_SKU"" ON wms_products(""SKU"");
CREATE INDEX IF NOT EXISTS ""IX_wms_products_Barcode"" ON wms_products(""Barcode"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_product_uoms (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ProductId"" uuid NOT NULL,
    ""Uom"" varchar(16) NOT NULL DEFAULT '',
    ""ConversionFactor"" numeric(18,6) NOT NULL DEFAULT 1,
    ""IsBase"" boolean NOT NULL DEFAULT false,
    CONSTRAINT ""PK_wms_product_uoms"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_product_uoms_ProductId"" ON wms_product_uoms(""ProductId"");");

            // ---- INVENTORY CONTROL ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_inventories (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""BinId"" uuid NOT NULL,
    ""ProductId"" uuid NOT NULL,
    ""Quantity"" int NOT NULL DEFAULT 0,
    CONSTRAINT ""PK_wms_inventories"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_inventories_BinProduct"" ON wms_inventories(""BinId"", ""ProductId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_serial_numbers (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""InventoryId"" uuid NOT NULL,
    ""Serial"" varchar(64) NOT NULL DEFAULT '',
    ""LotNo"" varchar(64) NULL,
    ""ExpiryDate"" timestamp NULL,
    ""Status"" varchar(16) NOT NULL DEFAULT 'Available',
    CONSTRAINT ""PK_wms_serial_numbers"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_serial_numbers_Serial"" ON wms_serial_numbers(""Serial"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_lot_numbers (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""InventoryId"" uuid NOT NULL,
    ""Lot"" varchar(64) NOT NULL DEFAULT '',
    ""ExpiryDate"" timestamp NOT NULL DEFAULT '9999-12-31',
    ""Qty"" numeric(18,4) NOT NULL DEFAULT 0,
    ""Status"" varchar(16) NOT NULL DEFAULT 'Available',
    CONSTRAINT ""PK_wms_lot_numbers"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_lot_numbers_Lot"" ON wms_lot_numbers(""Lot"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_inventory_transactions (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ProductId"" uuid NOT NULL,
    ""BinId"" uuid NOT NULL,
    ""Quantity"" int NOT NULL DEFAULT 0,
    ""TransactionType"" varchar(32) NOT NULL DEFAULT '',
    ""Timestamp"" timestamp NOT NULL DEFAULT now(),
    ""FIFOGroup"" varchar(64) NOT NULL DEFAULT '',
    CONSTRAINT ""PK_wms_inventory_transactions"" PRIMARY KEY (""Id"")
);");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_stock_ledger (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ProductId"" uuid NOT NULL,
    ""WarehouseId"" uuid NOT NULL,
    ""BinId"" uuid NULL,
    ""TxType"" varchar(32) NOT NULL DEFAULT '',
    ""QtyIn"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyOut"" numeric(18,4) NOT NULL DEFAULT 0,
    ""Balance"" numeric(18,4) NOT NULL DEFAULT 0,
    ""UnitCost"" numeric(18,4) NOT NULL DEFAULT 0,
    ""TotalCost"" numeric(18,4) NOT NULL DEFAULT 0,
    ""Reference"" varchar(64) NULL,
    ""LotNo"" varchar(64) NULL,
    ""SerialNo"" varchar(64) NULL,
    ""PostedAt"" timestamp NOT NULL DEFAULT now(),
    ""PostedBy"" varchar(64) NOT NULL DEFAULT '',
    ""DocumentId"" uuid NULL,
    CONSTRAINT ""PK_wms_stock_ledger"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_sl_product_wh"" ON wms_stock_ledger(""ProductId"", ""WarehouseId"", ""PostedAt"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_inventory_balances (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ProductId"" uuid NOT NULL,
    ""WarehouseId"" uuid NOT NULL,
    ""BinId"" uuid NULL,
    ""QtyOnHand"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyReserved"" numeric(18,4) NOT NULL DEFAULT 0,
    ""AvgCost"" numeric(18,4) NOT NULL DEFAULT 0,
    ""LastUpdated"" timestamp NOT NULL DEFAULT now(),
    CONSTRAINT ""PK_wms_inventory_balances"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_wms_inv_bal_unique"" ON wms_inventory_balances(""ProductId"", ""WarehouseId"", COALESCE(""BinId"", '00000000-0000-0000-0000-000000000000'));");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_fifo_layers (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ProductId"" uuid NOT NULL,
    ""WarehouseId"" uuid NOT NULL,
    ""BinId"" uuid NULL,
    ""ReceivedAt"" timestamp NOT NULL DEFAULT now(),
    ""LotNo"" varchar(64) NULL,
    ""QtyReceived"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyRemaining"" numeric(18,4) NOT NULL DEFAULT 0,
    ""UnitCost"" numeric(18,4) NOT NULL DEFAULT 0,
    ""ReceiptRef"" varchar(64) NOT NULL DEFAULT '',
    ""Exhausted"" boolean NOT NULL DEFAULT false,
    CONSTRAINT ""PK_wms_fifo_layers"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_fifo_product_wh"" ON wms_fifo_layers(""ProductId"", ""WarehouseId"", ""Exhausted"");");

            // ---- INBOUND / RECEIVING ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_purchase_receipts (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ReceiptNo"" varchar(32) NOT NULL DEFAULT '',
    ""WarehouseId"" uuid NOT NULL,
    ""SupplierId"" uuid NULL,
    ""SupplierRef"" varchar(64) NULL,
    ""ReceiptDate"" timestamp NOT NULL DEFAULT now(),
    ""Status"" varchar(24) NOT NULL DEFAULT 'Draft',
    ""Notes"" text NULL,
    ""CreatedBy"" varchar(64) NOT NULL DEFAULT '',
    ""CreatedAt"" timestamp NOT NULL DEFAULT now(),
    ""PostedAt"" timestamp NULL,
    CONSTRAINT ""PK_wms_purchase_receipts"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_wms_pr_no"" ON wms_purchase_receipts(""ReceiptNo"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_purchase_receipt_lines (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ReceiptId"" uuid NOT NULL,
    ""ProductId"" uuid NOT NULL,
    ""Sku"" varchar(64) NULL,
    ""Uom"" varchar(16) NOT NULL DEFAULT 'EACH',
    ""QtyExpected"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyReceived"" numeric(18,4) NOT NULL DEFAULT 0,
    ""UnitCost"" numeric(18,4) NOT NULL DEFAULT 0,
    ""LotNo"" varchar(64) NULL,
    ""SerialNo"" varchar(64) NULL,
    ""ExpiryDate"" timestamp NULL,
    ""PutawayBinId"" uuid NULL,
    CONSTRAINT ""PK_wms_purchase_receipt_lines"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_prl_receipt"" ON wms_purchase_receipt_lines(""ReceiptId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_putaway_tasks (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ReceiptId"" uuid NOT NULL,
    ""ReceiptLineId"" uuid NOT NULL,
    ""ProductId"" uuid NOT NULL,
    ""Sku"" varchar(64) NULL,
    ""Qty"" numeric(18,4) NOT NULL DEFAULT 0,
    ""LotNo"" varchar(64) NULL,
    ""SuggestedBinId"" uuid NULL,
    ""ActualBinId"" uuid NULL,
    ""Status"" varchar(24) NOT NULL DEFAULT 'Pending',
    ""AssignedTo"" varchar(64) NULL,
    ""CreatedAt"" timestamp NOT NULL DEFAULT now(),
    ""CompletedAt"" timestamp NULL,
    CONSTRAINT ""PK_wms_putaway_tasks"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_pt_receipt"" ON wms_putaway_tasks(""ReceiptId"");
CREATE INDEX IF NOT EXISTS ""IX_wms_pt_status"" ON wms_putaway_tasks(""Status"");");

            // ---- SALES ORDERS & RESERVATIONS ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_sales_orders (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""OrderNo"" varchar(32) NOT NULL DEFAULT '',
    ""ErpOrderId"" uuid NULL,
    ""WarehouseId"" uuid NOT NULL,
    ""CustomerId"" uuid NULL,
    ""CustomerRef"" varchar(64) NULL,
    ""OrderDate"" timestamp NOT NULL DEFAULT now(),
    ""RequiredDate"" timestamp NULL,
    ""Status"" varchar(24) NOT NULL DEFAULT 'Open',
    ""RouteCode"" varchar(32) NULL,
    ""CreatedBy"" varchar(64) NOT NULL DEFAULT '',
    ""CreatedAt"" timestamp NOT NULL DEFAULT now(),
    CONSTRAINT ""PK_wms_sales_orders"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_so_no"" ON wms_sales_orders(""OrderNo"");
CREATE INDEX IF NOT EXISTS ""IX_wms_so_status"" ON wms_sales_orders(""Status"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_sales_order_lines (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""SalesOrderId"" uuid NOT NULL,
    ""ProductId"" uuid NOT NULL,
    ""Sku"" varchar(64) NULL,
    ""Uom"" varchar(16) NOT NULL DEFAULT 'EACH',
    ""QtyOrdered"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyReserved"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyPicked"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyPacked"" numeric(18,4) NOT NULL DEFAULT 0,
    ""UnitPrice"" numeric(18,4) NOT NULL DEFAULT 0,
    CONSTRAINT ""PK_wms_sales_order_lines"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_sol_order"" ON wms_sales_order_lines(""SalesOrderId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_reservations (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""ProductId"" uuid NOT NULL,
    ""WarehouseId"" uuid NOT NULL,
    ""BinId"" uuid NULL,
    ""SalesOrderId"" uuid NOT NULL,
    ""SalesOrderLineId"" uuid NULL,
    ""QtyReserved"" numeric(18,4) NOT NULL DEFAULT 0,
    ""LotNo"" varchar(64) NULL,
    ""Status"" varchar(16) NOT NULL DEFAULT 'Active',
    ""ReservedAt"" timestamp NOT NULL DEFAULT now(),
    ""ReservedBy"" varchar(64) NOT NULL DEFAULT '',
    CONSTRAINT ""PK_wms_reservations"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_res_product_wh"" ON wms_reservations(""ProductId"", ""WarehouseId"", ""Status"");");

            // ---- STOCK COUNTS ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_stock_counts (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""CountNo"" varchar(32) NOT NULL DEFAULT '',
    ""WarehouseId"" uuid NOT NULL,
    ""CountType"" varchar(16) NOT NULL DEFAULT 'Cycle',
    ""Status"" varchar(16) NOT NULL DEFAULT 'Draft',
    ""CreatedAt"" timestamp NOT NULL DEFAULT now(),
    ""CreatedBy"" varchar(64) NOT NULL DEFAULT '',
    ""StartedAt"" timestamp NULL,
    ""PostedAt"" timestamp NULL,
    ""Notes"" text NULL,
    CONSTRAINT ""PK_wms_stock_counts"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_wms_sc_no"" ON wms_stock_counts(""CountNo"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_stock_count_lines (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""StockCountId"" uuid NOT NULL,
    ""ProductId"" uuid NOT NULL,
    ""Sku"" varchar(64) NULL,
    ""BinId"" uuid NULL,
    ""LotNo"" varchar(64) NULL,
    ""QtyExpected"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyActual"" numeric(18,4) NULL,
    ""UnitCost"" numeric(18,4) NOT NULL DEFAULT 0,
    ""IsPosted"" boolean NOT NULL DEFAULT false,
    CONSTRAINT ""PK_wms_stock_count_lines"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_scl_count"" ON wms_stock_count_lines(""StockCountId"");");

            // ---- ADJUSTMENTS ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_adjustments (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""AdjustmentNo"" varchar(32) NOT NULL DEFAULT '',
    ""WarehouseId"" uuid NOT NULL,
    ""Reason"" varchar(256) NOT NULL DEFAULT '',
    ""Status"" varchar(16) NOT NULL DEFAULT 'Draft',
    ""CreatedAt"" timestamp NOT NULL DEFAULT now(),
    ""CreatedBy"" varchar(64) NOT NULL DEFAULT '',
    ""PostedAt"" timestamp NULL,
    ""StockCountId"" uuid NULL,
    CONSTRAINT ""PK_wms_adjustments"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_wms_adj_no"" ON wms_adjustments(""AdjustmentNo"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_adjustment_lines (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""AdjustmentId"" uuid NOT NULL,
    ""ProductId"" uuid NOT NULL,
    ""Sku"" varchar(64) NULL,
    ""BinId"" uuid NULL,
    ""LotNo"" varchar(64) NULL,
    ""QtyAdjust"" numeric(18,4) NOT NULL DEFAULT 0,
    ""UnitCost"" numeric(18,4) NOT NULL DEFAULT 0,
    CONSTRAINT ""PK_wms_adjustment_lines"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_adjl_adj"" ON wms_adjustment_lines(""AdjustmentId"");");

            // ---- REPLENISHMENT ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_replenishment_tasks (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""WarehouseId"" uuid NOT NULL,
    ""ProductId"" uuid NOT NULL,
    ""Sku"" varchar(64) NULL,
    ""FromBinId"" uuid NOT NULL,
    ""ToBinId"" uuid NOT NULL,
    ""QtyRequired"" numeric(18,4) NOT NULL DEFAULT 0,
    ""QtyMoved"" numeric(18,4) NULL,
    ""Status"" varchar(16) NOT NULL DEFAULT 'Pending',
    ""AssignedTo"" varchar(64) NULL,
    ""CreatedAt"" timestamp NOT NULL DEFAULT now(),
    ""CompletedAt"" timestamp NULL,
    CONSTRAINT ""PK_wms_replenishment_tasks"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_rt_status"" ON wms_replenishment_tasks(""Status"");");

            // ---- AUDIT / CONTROL ----
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_audit_logs (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""EntityType"" varchar(64) NOT NULL DEFAULT '',
    ""EntityId"" uuid NULL,
    ""Action"" varchar(64) NOT NULL DEFAULT '',
    ""OldValue"" text NULL,
    ""NewValue"" text NULL,
    ""PerformedBy"" varchar(64) NOT NULL DEFAULT '',
    ""PerformedAt"" timestamp NOT NULL DEFAULT now(),
    ""IpAddress"" varchar(64) NULL,
    CONSTRAINT ""PK_wms_audit_logs"" PRIMARY KEY (""Id"")
);
CREATE INDEX IF NOT EXISTS ""IX_wms_al_entity"" ON wms_audit_logs(""EntityType"", ""EntityId"");");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_document_sequences (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""DocumentType"" varchar(32) NOT NULL DEFAULT '',
    ""Prefix"" varchar(16) NOT NULL DEFAULT '',
    ""LastNumber"" int NOT NULL DEFAULT 0,
    ""Format"" varchar(64) NOT NULL DEFAULT '{prefix}{number:D6}',
    CONSTRAINT ""PK_wms_document_sequences"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_wms_ds_type"" ON wms_document_sequences(""DocumentType"");

INSERT INTO wms_document_sequences (""Id"", ""DocumentType"", ""Prefix"", ""LastNumber"")
VALUES
  (gen_random_uuid(), 'WAVE', 'W-', 0),
  (gen_random_uuid(), 'RECEIPT', 'GRN-', 0),
  (gen_random_uuid(), 'PACKAGE', 'PKG-', 0),
  (gen_random_uuid(), 'COUNT', 'SC-', 0),
  (gen_random_uuid(), 'ADJUSTMENT', 'ADJ-', 0),
  (gen_random_uuid(), 'LOADING', 'LS-', 0),
  (gen_random_uuid(), 'SALESORDER', 'SO-', 0)
ON CONFLICT DO NOTHING;");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS wms_idempotency_keys (
    ""Id"" uuid NOT NULL DEFAULT gen_random_uuid(),
    ""Key"" varchar(128) NOT NULL DEFAULT '',
    ""OperationType"" varchar(64) NOT NULL DEFAULT '',
    ""ResultId"" uuid NULL,
    ""CreatedAt"" timestamp NOT NULL DEFAULT now(),
    ""ExpiresAt"" timestamp NOT NULL DEFAULT now() + interval '24 hours',
    CONSTRAINT ""PK_wms_idempotency_keys"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_wms_ik_key"" ON wms_idempotency_keys(""Key"");");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_idempotency_keys;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_document_sequences;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_audit_logs;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_replenishment_tasks;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_adjustment_lines;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_adjustments;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_stock_count_lines;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_stock_counts;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_reservations;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_sales_order_lines;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_sales_orders;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_putaway_tasks;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_purchase_receipt_lines;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_purchase_receipts;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_fifo_layers;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_inventory_balances;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_stock_ledger;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_inventory_transactions;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_lot_numbers;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_serial_numbers;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_inventories;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_product_uoms;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_products;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_bins;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_locations;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_shelves;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_racks;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_aisles;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_zones;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS wms_warehouses;");
        }
    }
}
