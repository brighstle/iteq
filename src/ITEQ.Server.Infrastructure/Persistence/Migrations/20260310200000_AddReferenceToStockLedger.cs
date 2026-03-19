using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITEQ.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReferenceToStockLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "StockLedgers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "StockLedgers",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Reference", table: "StockLedgers");
            migrationBuilder.DropColumn(name: "CreatedBy", table: "StockLedgers");
        }
    }
}
