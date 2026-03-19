using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITEQ.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GLEntries_JournalId",
                table: "GLEntries");

            migrationBuilder.DropIndex(
                name: "IX_Bins_WarehouseId",
                table: "Bins");

            migrationBuilder.CreateIndex(
                name: "IX_Warehouses_Code",
                table: "Warehouses",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockLedgers_BranchId",
                table: "StockLedgers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_StockLedgers_ProductId_WarehouseId_BinId_Date",
                table: "StockLedgers",
                columns: new[] { "ProductId", "WarehouseId", "BinId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Name",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_Sku",
                table: "Products",
                column: "Sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GLJournals_BranchId_Date",
                table: "GLJournals",
                columns: new[] { "BranchId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_GLEntries_JournalId_AccountId",
                table: "GLEntries",
                columns: new[] { "JournalId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FifoLayers_BranchId",
                table: "FifoLayers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_FifoLayers_ProductId_WarehouseId_BinId_Date",
                table: "FifoLayers",
                columns: new[] { "ProductId", "WarehouseId", "BinId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_ChartOfAccounts_Code",
                table: "ChartOfAccounts",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Branches_Code",
                table: "Branches",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bins_WarehouseId_Name",
                table: "Bins",
                columns: new[] { "WarehouseId", "Name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Warehouses_Code",
                table: "Warehouses");

            migrationBuilder.DropIndex(
                name: "IX_Users_Username",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_StockLedgers_BranchId",
                table: "StockLedgers");

            migrationBuilder.DropIndex(
                name: "IX_StockLedgers_ProductId_WarehouseId_BinId_Date",
                table: "StockLedgers");

            migrationBuilder.DropIndex(
                name: "IX_Roles_Name",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Products_Sku",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_GLJournals_BranchId_Date",
                table: "GLJournals");

            migrationBuilder.DropIndex(
                name: "IX_GLEntries_JournalId_AccountId",
                table: "GLEntries");

            migrationBuilder.DropIndex(
                name: "IX_FifoLayers_BranchId",
                table: "FifoLayers");

            migrationBuilder.DropIndex(
                name: "IX_FifoLayers_ProductId_WarehouseId_BinId_Date",
                table: "FifoLayers");

            migrationBuilder.DropIndex(
                name: "IX_ChartOfAccounts_Code",
                table: "ChartOfAccounts");

            migrationBuilder.DropIndex(
                name: "IX_Branches_Code",
                table: "Branches");

            migrationBuilder.DropIndex(
                name: "IX_Bins_WarehouseId_Name",
                table: "Bins");

            migrationBuilder.CreateIndex(
                name: "IX_GLEntries_JournalId",
                table: "GLEntries",
                column: "JournalId");

            migrationBuilder.CreateIndex(
                name: "IX_Bins_WarehouseId",
                table: "Bins",
                column: "WarehouseId");
        }
    }
}
