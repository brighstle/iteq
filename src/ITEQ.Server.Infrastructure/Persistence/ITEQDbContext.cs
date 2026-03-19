using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Infrastructure.Persistence
{
    public class ITEQDbContext : DbContext
    {
        public ITEQDbContext(DbContextOptions<ITEQDbContext> options) : base(options) { }

        public DbSet<Branch> Branches { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<UserBranchAccess> UserBranchAccesses { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }
        public DbSet<ChartOfAccount> ChartOfAccounts { get; set; }
        public DbSet<GLJournal> GLJournals { get; set; }
        public DbSet<GLEntry> GLEntries { get; set; }
        public DbSet<FiscalPeriod> FiscalPeriods { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<Bin> Bins { get; set; }
        public DbSet<StockLedger> StockLedgers { get; set; }
        public DbSet<FifoLayer> FifoLayers { get; set; }
        public DbSet<StockTransfer> StockTransfers { get; set; }
        public DbSet<StockCount> StockCounts { get; set; }
        public DbSet<StockCountBin> StockCountBins { get; set; }
        public DbSet<StockCountLine> StockCountLines { get; set; }
        public DbSet<LoadingSheet> LoadingSheets { get; set; }

        public DbSet<StockEntry> StockEntries { get; set; }

        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<BankAccount> BankAccounts { get; set; }
        public DbSet<BankStatement> BankStatements { get; set; }
        public DbSet<MpesaSettlement> MpesaSettlements { get; set; }

        // VAT Entities
        public DbSet<VatRate> VatRates { get; set; }
        public DbSet<VatCategory> VatCategories { get; set; }
        public DbSet<VatPosting> VatPostings { get; set; }

        // ERP Entities
        public DbSet<SalesOrder> SalesOrders { get; set; }
        public DbSet<SalesOrderItem> SalesOrderItems { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<Payment> Payments { get; set; }

        // Stock Reservation & QC Entities
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<QcInspection> QcInspections { get; set; }
        public DbSet<QcDefect> QcDefects { get; set; }
        public DbSet<QcDocumentation> QcDocumentation { get; set; }
        public DbSet<QcApproval> QcApprovals { get; set; }

        // POS Module Entities
        public DbSet<POSCustomer> POSCustomers { get; set; }
        public DbSet<POSProduct> POSProducts { get; set; }
        public DbSet<POSInventory> POSInventories { get; set; }
        public DbSet<POSSale> POSSales { get; set; }
        public DbSet<POSSaleItem> POSSaleItems { get; set; }
        public DbSet<POSPayment> POSPayments { get; set; }
        public DbSet<POSStockMove> POSStockMoves { get; set; }

        // Keyless entity for querying iteq.stores table - used by test endpoints
        public DbSet<StoreRow> Stores { get; set; }
            // Payroll/HR placeholder tables for build
            public DbSet<PayrollRun> PayrollRuns { get; set; }
            public DbSet<Payslip> Payslips { get; set; }
            public DbSet<StatutoryDeduction> StatutoryDeductions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // DO NOT set global default schema - existing migrations use public schema
            // Only POS entities will explicitly use iteq schema

            // Configure StoreRow as keyless entity (read-only view of iteq.stores table)
            modelBuilder.Entity<StoreRow>()
                .HasNoKey()
                .ToTable("stores", schema: "iteq");

            // Indexes for branch_id, date, and keys
            modelBuilder.Entity<Branch>().HasIndex(b => b.Code).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<Role>().HasIndex(r => r.Name).IsUnique();
            modelBuilder.Entity<SystemSetting>().HasIndex(s => s.SettingKey).IsUnique();
            modelBuilder.Entity<ChartOfAccount>().HasIndex(a => a.Code).IsUnique();
            modelBuilder.Entity<GLJournal>().HasIndex(j => new { j.BranchId, j.Date });
            modelBuilder.Entity<GLEntry>().HasIndex(e => new { e.JournalId, e.AccountId });
            modelBuilder.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
            modelBuilder.Entity<StockEntry>().HasIndex(s => new { s.ProductId, s.Date });
            modelBuilder.Entity<Warehouse>().HasIndex(w => w.Code).IsUnique();
            modelBuilder.Entity<Bin>().HasIndex(b => new { b.WarehouseId, b.Name });
            modelBuilder.Entity<StockLedger>().HasIndex(s => new { s.ProductId, s.WarehouseId, s.BinId, s.Date });
            modelBuilder.Entity<StockLedger>().HasIndex(s => s.BranchId);
            modelBuilder.Entity<FifoLayer>().HasIndex(f => new { f.ProductId, f.WarehouseId, f.BinId, f.Date });
            modelBuilder.Entity<FifoLayer>().HasIndex(f => f.BranchId);
            modelBuilder.Entity<StockCount>().ToTable("stock_counts");
            modelBuilder.Entity<StockCountBin>().ToTable("stock_count_bins");
            modelBuilder.Entity<StockCountLine>().ToTable("stock_count_lines");
            modelBuilder.Entity<StockCount>().HasMany(x => x.Bins).WithOne(x => x.StockCount).HasForeignKey(x => x.StockCountId);
            modelBuilder.Entity<StockCount>().HasMany(x => x.Lines).WithOne(x => x.StockCount).HasForeignKey(x => x.StockCountId);
            modelBuilder.Entity<StockCountBin>().HasIndex(x => new { x.StockCountId, x.BinId }).IsUnique();
            modelBuilder.Entity<StockCountLine>().HasIndex(x => new { x.StockCountId, x.BinId, x.ProductId }).IsUnique();

            // QC & Reservation Indexes
            modelBuilder.Entity<Reservation>().HasIndex(r => new { r.SalesOrderId, r.ProductId });
            modelBuilder.Entity<Reservation>().HasIndex(r => r.IsPicked);
            modelBuilder.Entity<QcInspection>().HasIndex(q => new { q.ReceiptId, q.ProductId });
            modelBuilder.Entity<QcInspection>().HasIndex(q => q.Status);
            modelBuilder.Entity<QcDefect>().HasIndex(d => d.QcInspectionId);
            modelBuilder.Entity<QcDocumentation>().HasIndex(d => d.QcInspectionId);

            // POS Module Mappings
            ConfigurePOSEntities(modelBuilder);

            // Relationships and additional indexes can be added as needed
        }

        private void ConfigurePOSEntities(ModelBuilder modelBuilder)
        {
            // POSCustomer (iteq.customers table)
            modelBuilder.Entity<POSCustomer>(entity =>
            {
                entity.ToTable("customers", schema: "iteq");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
                entity.Property(e => e.Code).HasMaxLength(100);
                entity.Property(e => e.Phone).HasMaxLength(50);
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.Location).HasMaxLength(255);
                entity.Property(e => e.Balance).HasPrecision(18, 2);
                entity.Property(e => e.Credit).HasPrecision(18, 2);
                entity.HasIndex(e => e.Code).IsUnique().HasFilter("\"Code\" IS NOT NULL AND \"Code\" <> ''");
            });

            // POSProduct (iteq.products table)
            modelBuilder.Entity<POSProduct>(entity =>
            {
                entity.ToTable("products", schema: "iteq");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Sku).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Barcode).HasMaxLength(100);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.CostPrice).HasPrecision(18, 2);
                entity.Property(e => e.SellPrice).HasPrecision(18, 2);
                entity.Property(e => e.TaxRate).HasPrecision(5, 2);
                entity.HasIndex(e => e.Sku).IsUnique();
                // Barcode is optional; only enforce uniqueness when non-null/non-empty
                entity.HasIndex(e => e.Barcode).IsUnique().HasFilter("barcode IS NOT NULL AND barcode <> ''");
            });

            // POSInventory (iteq.inventory table) - Composite key
            modelBuilder.Entity<POSInventory>(entity =>
            {
                entity.ToTable("inventory", schema: "iteq");
                entity.HasKey(e => new { e.StoreId, e.ProductId });
                entity.Property(e => e.QtyOnHand).HasDefaultValue(0);
                entity.HasOne(e => e.Product)
                    .WithMany(p => p.InventoryRecords)
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // POSSale (iteq.sales table)
            modelBuilder.Entity<POSSale>(entity =>
            {
                entity.ToTable("sales", schema: "iteq");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SaleNo).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Subtotal).HasPrecision(18, 2);
                entity.Property(e => e.DiscountTotal).HasPrecision(18, 2);
                entity.Property(e => e.TaxTotal).HasPrecision(18, 2);
                entity.Property(e => e.Total).HasPrecision(18, 2);
                entity.Property(e => e.Status).HasMaxLength(50);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.HasIndex(e => e.SaleNo).IsUnique();
                entity.HasMany(e => e.Items)
                    .WithOne(i => i.Sale)
                    .HasForeignKey(i => i.SaleId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasMany(e => e.Payments)
                    .WithOne(p => p.Sale)
                    .HasForeignKey(p => p.SaleId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // POSSaleItem (iteq.sale_items table)
            modelBuilder.Entity<POSSaleItem>(entity =>
            {
                entity.ToTable("sale_items", schema: "iteq");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
                entity.Property(e => e.TaxRate).HasPrecision(5, 2);
                entity.Property(e => e.DiscountAmount).HasPrecision(18, 2);
                entity.Property(e => e.LineTotal).HasPrecision(18, 2);
                entity.HasOne(e => e.Sale)
                    .WithMany(s => s.Items)
                    .HasForeignKey(e => e.SaleId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Product)
                    .WithMany(p => p.SaleItems)
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // POSPayment (iteq.payments table)
            modelBuilder.Entity<POSPayment>(entity =>
            {
                entity.ToTable("payments", schema: "iteq");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Method).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Amount).HasPrecision(18, 2);
                entity.Property(e => e.RefNo).HasMaxLength(100);
                entity.HasOne(e => e.Sale)
                    .WithMany(s => s.Payments)
                    .HasForeignKey(e => e.SaleId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // POSStockMove (iteq.stock_moves table)
            modelBuilder.Entity<POSStockMove>(entity =>
            {
                entity.ToTable("stock_moves", schema: "iteq");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MoveType).IsRequired().HasMaxLength(50);
                entity.Property(e => e.ReferenceType).HasMaxLength(50);
                entity.Property(e => e.ReferenceId).HasMaxLength(100);
                entity.Property(e => e.UnitCost).HasPrecision(18, 2);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.HasOne(e => e.Product)
                    .WithMany(p => p.StockMoves)
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.StoreId, e.MoveDate });
            });
        }
    }

    /// <summary>
    /// Keyless entity for reading store data from iteq.stores table.
    /// Used by DbTestController for testing database connectivity.
    /// </summary>
    public class StoreRow
    {
        public long Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
    }
}
