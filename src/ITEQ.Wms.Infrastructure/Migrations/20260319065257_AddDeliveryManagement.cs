using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITEQ.Wms.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wms_drivers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    FirstName = table.Column<string>(type: "text", nullable: false),
                    LastName = table.Column<string>(type: "text", nullable: false),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    LicenseNumber = table.Column<string>(type: "text", nullable: true),
                    LicenseExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeactivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_drivers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_vehicles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationNumber = table.Column<string>(type: "text", nullable: false),
                    Make = table.Column<string>(type: "text", nullable: true),
                    Model = table.Column<string>(type: "text", nullable: true),
                    Color = table.Column<string>(type: "text", nullable: true),
                    CapacityKg = table.Column<decimal>(type: "numeric", nullable: true),
                    CapacityUnits = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeactivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_vehicles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_delivery_confirmations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoadingSheetId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmationNo = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ConfirmedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConfirmedBy = table.Column<string>(type: "text", nullable: true),
                    SignatureData = table.Column<string>(type: "text", nullable: true),
                    PhotoUrl = table.Column<string>(type: "text", nullable: true),
                    QtyDelivered = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyExpected = table.Column<decimal>(type: "numeric", nullable: false),
                    DeliveryNotes = table.Column<string>(type: "text", nullable: true),
                    CustomerDeliveryAddress = table.Column<string>(type: "text", nullable: true),
                    DeliveryDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveryCoordinates = table.Column<string>(type: "text", nullable: true),
                    DriverId = table.Column<Guid>(type: "uuid", nullable: true),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: true),
                    RouteCode = table.Column<string>(type: "text", nullable: true),
                    ScheduledDeliveryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveryMode = table.Column<string>(type: "text", nullable: true),
                    ExceptionCode = table.Column<string>(type: "text", nullable: true),
                    ExceptionReason = table.Column<string>(type: "text", nullable: true),
                    ExceptionAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExceptionHandledBy = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_delivery_confirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_delivery_confirmations_wms_drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "wms_drivers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_wms_delivery_confirmations_wms_loading_sheets_LoadingSheetId",
                        column: x => x.LoadingSheetId,
                        principalTable: "wms_loading_sheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_wms_delivery_confirmations_wms_vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "wms_vehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "wms_delivery_exceptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveryConfirmationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExceptionCode = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    QtyAffected = table.Column<decimal>(type: "numeric", nullable: true),
                    ResolutionRequired = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ReportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_delivery_exceptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_delivery_exceptions_wms_delivery_confirmations_Delivery~",
                        column: x => x.DeliveryConfirmationId,
                        principalTable: "wms_delivery_confirmations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wms_delivery_line_confirmations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveryConfirmationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    QtyExpected = table.Column<decimal>(type: "numeric", nullable: false),
                    QtyDelivered = table.Column<decimal>(type: "numeric", nullable: false),
                    Condition = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wms_delivery_line_confirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_delivery_line_confirmations_wms_delivery_confirmations_~",
                        column: x => x.DeliveryConfirmationId,
                        principalTable: "wms_delivery_confirmations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_ConfirmationNo",
                table: "wms_delivery_confirmations",
                column: "ConfirmationNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_DriverId",
                table: "wms_delivery_confirmations",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_LoadingSheetId",
                table: "wms_delivery_confirmations",
                column: "LoadingSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_RouteCode",
                table: "wms_delivery_confirmations",
                column: "RouteCode");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_ScheduledDeliveryDate_DriverId",
                table: "wms_delivery_confirmations",
                columns: new[] { "ScheduledDeliveryDate", "DriverId" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_Status_CreatedAt",
                table: "wms_delivery_confirmations",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_VehicleId",
                table: "wms_delivery_confirmations",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_exceptions_DeliveryConfirmationId_Status",
                table: "wms_delivery_exceptions",
                columns: new[] { "DeliveryConfirmationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_line_confirmations_DeliveryConfirmationId",
                table: "wms_delivery_line_confirmations",
                column: "DeliveryConfirmationId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_drivers_Code",
                table: "wms_drivers",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_drivers_IsActive",
                table: "wms_drivers",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_wms_vehicles_IsActive",
                table: "wms_vehicles",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_wms_vehicles_RegistrationNumber",
                table: "wms_vehicles",
                column: "RegistrationNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wms_delivery_exceptions");

            migrationBuilder.DropTable(
                name: "wms_delivery_line_confirmations");

            migrationBuilder.DropTable(
                name: "wms_delivery_confirmations");

            migrationBuilder.DropTable(
                name: "wms_drivers");

            migrationBuilder.DropTable(
                name: "wms_vehicles");
        }
    }
}
