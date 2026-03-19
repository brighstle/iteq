using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace ITEQ.Wms.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                        name: "FK_wms_delivery_confirmations_wms_loading_sheets_LoadingSheetId",
                        column: x => x.LoadingSheetId,
                        principalTable: "wms_loading_sheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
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
                        name: "FK_wms_delivery_exceptions_wms_delivery_confirmations_DeliveryConfirmationId",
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
                        name: "FK_wms_delivery_line_confirmations_wms_delivery_confirmations_DeliveryConfirmationId",
                        column: x => x.DeliveryConfirmationId,
                        principalTable: "wms_delivery_confirmations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create indexes
            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_LoadingSheetId",
                table: "wms_delivery_confirmations",
                column: "LoadingSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_ConfirmationNo",
                table: "wms_delivery_confirmations",
                column: "ConfirmationNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_confirmations_Status",
                table: "wms_delivery_confirmations",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_exceptions_DeliveryConfirmationId",
                table: "wms_delivery_exceptions",
                column: "DeliveryConfirmationId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_exceptions_Status",
                table: "wms_delivery_exceptions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_wms_delivery_line_confirmations_DeliveryConfirmationId",
                table: "wms_delivery_line_confirmations",
                column: "DeliveryConfirmationId");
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
        }
    }
}
