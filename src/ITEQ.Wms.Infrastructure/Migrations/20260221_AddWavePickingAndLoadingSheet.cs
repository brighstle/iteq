using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ITEQ.Wms.Infrastructure.Migrations
{
    public partial class AddWavePickingAndLoadingSheet : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // WAVE PICKING
            migrationBuilder.CreateTable(
                name: "wms_waves",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    WaveNo = table.Column<string>(maxLength: 32, nullable: false),
                    WarehouseId = table.Column<Guid>(nullable: false),
                    Status = table.Column<string>(maxLength: 24, nullable: false),
                    CriteriaJson = table.Column<string>(nullable: true),
                    CreatedAt = table.Column<DateTime>(nullable: false),
                    CreatedBy = table.Column<string>(maxLength: 64, nullable: false),
                    ReleasedAt = table.Column<DateTime>(nullable: true),
                    ReleasedBy = table.Column<string>(maxLength: 64, nullable: true)
                },
                constraints: table => { table.PrimaryKey("PK_wms_waves", x => x.Id); });
            migrationBuilder.CreateIndex(
                name: "IX_wms_waves_WaveNo",
                table: "wms_waves",
                column: "WaveNo",
                unique: true);

            migrationBuilder.CreateTable(
                name: "wms_wave_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    WaveId = table.Column<Guid>(nullable: false),
                    OrderId = table.Column<Guid>(nullable: false),
                    OrderNo = table.Column<string>(maxLength: 32, nullable: false),
                    CustomerId = table.Column<Guid>(nullable: false),
                    ShipDate = table.Column<DateTime>(nullable: false),
                    RouteCode = table.Column<string>(maxLength: 32, nullable: true)
                },
                constraints: table => { table.PrimaryKey("PK_wms_wave_orders", x => x.Id); });

            migrationBuilder.CreateTable(
                name: "wms_wave_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    WaveId = table.Column<Guid>(nullable: false),
                    ProductId = table.Column<Guid>(nullable: false),
                    Sku = table.Column<string>(maxLength: 64, nullable: false),
                    Uom = table.Column<string>(maxLength: 16, nullable: false),
                    RequiredQty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PickedQty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PreferredBinId = table.Column<Guid>(nullable: true),
                    SortKey = table.Column<string>(maxLength: 64, nullable: true),
                    LotNo = table.Column<string>(maxLength: 64, nullable: true),
                    SerialControlled = table.Column<bool>(nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_wms_wave_lines", x => x.Id); });
            migrationBuilder.CreateIndex(
                name: "IX_wms_wave_lines_WaveId_ProductId",
                table: "wms_wave_lines",
                columns: new[] { "WaveId", "ProductId" });

            migrationBuilder.CreateTable(
                name: "wms_wave_allocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    WaveLineId = table.Column<Guid>(nullable: false),
                    OrderId = table.Column<Guid>(nullable: false),
                    OrderLineId = table.Column<Guid>(nullable: false),
                    AllocQty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PackedQty = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_wms_wave_allocations", x => x.Id); });

            migrationBuilder.CreateTable(
                name: "wms_wave_picks",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    WaveId = table.Column<Guid>(nullable: false),
                    PickerUserId = table.Column<Guid>(nullable: false),
                    PickedAt = table.Column<DateTime>(nullable: false),
                    BinId = table.Column<Guid>(nullable: false),
                    ProductId = table.Column<Guid>(nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    LotNo = table.Column<string>(maxLength: 64, nullable: true),
                    SerialNo = table.Column<string>(maxLength: 64, nullable: true)
                },
                constraints: table => { table.PrimaryKey("PK_wms_wave_picks", x => x.Id); });

            // PACKING
            migrationBuilder.CreateTable(
                name: "wms_packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    PackageNo = table.Column<string>(maxLength: 32, nullable: false),
                    WaveId = table.Column<Guid>(nullable: false),
                    OrderId = table.Column<Guid>(nullable: false),
                    Status = table.Column<string>(maxLength: 24, nullable: false),
                    Weight = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CreatedAt = table.Column<DateTime>(nullable: false),
                    CreatedBy = table.Column<string>(maxLength: 64, nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_wms_packages", x => x.Id); });
            migrationBuilder.CreateIndex(
                name: "IX_wms_packages_PackageNo",
                table: "wms_packages",
                column: "PackageNo",
                unique: true);

            migrationBuilder.CreateTable(
                name: "wms_package_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    PackageId = table.Column<Guid>(nullable: false),
                    ProductId = table.Column<Guid>(nullable: false),
                    Sku = table.Column<string>(maxLength: 64, nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    LotNo = table.Column<string>(maxLength: 64, nullable: true),
                    SerialNo = table.Column<string>(maxLength: 64, nullable: true)
                },
                constraints: table => { table.PrimaryKey("PK_wms_package_lines", x => x.Id); });

            // LOADING SHEET
            migrationBuilder.CreateTable(
                name: "wms_loading_sheets",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    LoadingSheetNo = table.Column<string>(maxLength: 32, nullable: false),
                    WaveId = table.Column<Guid>(nullable: true),
                    RouteCode = table.Column<string>(maxLength: 32, nullable: true),
                    VehicleRef = table.Column<string>(maxLength: 64, nullable: true),
                    DriverName = table.Column<string>(maxLength: 64, nullable: true),
                    Status = table.Column<string>(maxLength: 24, nullable: false),
                    CreatedAt = table.Column<DateTime>(nullable: false),
                    CreatedBy = table.Column<string>(maxLength: 64, nullable: false),
                    DispatchedAt = table.Column<DateTime>(nullable: true),
                    DeliveredAt = table.Column<DateTime>(nullable: true)
                },
                constraints: table => { table.PrimaryKey("PK_wms_loading_sheets", x => x.Id); });
            migrationBuilder.CreateIndex(
                name: "IX_wms_loading_sheets_LoadingSheetNo",
                table: "wms_loading_sheets",
                column: "LoadingSheetNo",
                unique: true);

            migrationBuilder.CreateTable(
                name: "wms_loading_sheet_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    LoadingSheetId = table.Column<Guid>(nullable: false),
                    OrderId = table.Column<Guid>(nullable: false),
                    OrderNo = table.Column<string>(maxLength: 32, nullable: false),
                    CustomerId = table.Column<Guid>(nullable: false),
                    TotalPackages = table.Column<int>(nullable: false),
                    TotalQty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalWeight = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_wms_loading_sheet_orders", x => x.Id); });

            migrationBuilder.CreateTable(
                name: "wms_loading_sheet_packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    LoadingSheetId = table.Column<Guid>(nullable: false),
                    PackageId = table.Column<Guid>(nullable: false),
                    PackageNo = table.Column<string>(maxLength: 32, nullable: false),
                    LoadedAt = table.Column<DateTime>(nullable: true),
                    LoadedBy = table.Column<string>(maxLength: 64, nullable: true)
                },
                constraints: table => { table.PrimaryKey("PK_wms_loading_sheet_packages", x => x.Id); });
            migrationBuilder.CreateIndex(
                name: "IX_wms_loading_sheet_packages_LoadingSheetId_PackageId",
                table: "wms_loading_sheet_packages",
                columns: new[] { "LoadingSheetId", "PackageId" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("wms_loading_sheet_packages");
            migrationBuilder.DropTable("wms_loading_sheet_orders");
            migrationBuilder.DropTable("wms_loading_sheets");
            migrationBuilder.DropTable("wms_package_lines");
            migrationBuilder.DropTable("wms_packages");
            migrationBuilder.DropTable("wms_wave_picks");
            migrationBuilder.DropTable("wms_wave_allocations");
            migrationBuilder.DropTable("wms_wave_lines");
            migrationBuilder.DropTable("wms_wave_orders");
            migrationBuilder.DropTable("wms_waves");
        }
    }
}
