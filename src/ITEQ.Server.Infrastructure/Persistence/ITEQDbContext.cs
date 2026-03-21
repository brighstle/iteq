using ITEQ.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Persistence;

public class ITEQDbContext : DbContext
{
    public ITEQDbContext(DbContextOptions<ITEQDbContext> options) : base(options)
    {
    }

    // Core ERP / Admin
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserBranchAccess> UserBranchAccesses => Set<UserBranchAccess>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    // Master data
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Bin> Bins => Set<Bin>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    // public DbSet<Store> Stores => Set<Store>();  // TODO: Store entity not found - check naming

    // Inventory / stock
    public DbSet<StockLedger> StockLedgers => Set<StockLedger>();
    public DbSet<StockCount> StockCounts => Set<StockCount>();
    public DbSet<StockEntry> StockEntries => Set<StockEntry>();
    public DbSet<FifoLayer> FifoLayers => Set<FifoLayer>();
    public DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();

    // POS / ERP
    public DbSet<POSSale> PosSales => Set<POSSale>();
    public DbSet<POSSale> POSSales => Set<POSSale>();  // Alias for compatibility
    public DbSet<POSCustomer> POSCustomers => Set<POSCustomer>();
    public DbSet<POSProduct> POSProducts => Set<POSProduct>();
    public DbSet<POSInventory> POSInventories => Set<POSInventory>();
    public DbSet<POSSaleItem> POSSaleItems => Set<POSSaleItem>();
    public DbSet<POSPayment> POSPayments => Set<POSPayment>();
    public DbSet<POSStockMove> POSStockMoves => Set<POSStockMove>();

    // Finance / banking
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankRecon> BankRecons => Set<BankRecon>();
    public DbSet<BankStatement> BankStatements => Set<BankStatement>();
    public DbSet<GLEntry> GLEntries => Set<GLEntry>();
    public DbSet<GLJournal> GLJournals => Set<GLJournal>();
    public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
    public DbSet<Vat> Vats => Set<Vat>();
    public DbSet<MpesaSettlement> MpesaSettlements => Set<MpesaSettlement>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();

    // Payroll
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<StatutoryDeduction> StatutoryDeductions => Set<StatutoryDeduction>();

    // QC / Quality Control
    public DbSet<QcInspection> QcInspections => Set<QcInspection>();
    public DbSet<QcDefect> QcDefects => Set<QcDefect>();
    public DbSet<QcApproval> QcApprovals => Set<QcApproval>();
    public DbSet<QcDocumentation> QcDocumentation => Set<QcDocumentation>();

    // Dispatch / WMS bridge
    public DbSet<LoadingSheet> LoadingSheets => Set<LoadingSheet>();
    public DbSet<PickPackDispatch> PickPackDispatches => Set<PickPackDispatch>();
    public DbSet<EtimsOutbox> EtimsOutbox => Set<EtimsOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // PERMANENT FIX:
        // This API must use ONE schema consistently.
        modelBuilder.HasDefaultSchema("public");

        ConfigureSecurity(modelBuilder);
        ConfigureMasters(modelBuilder);
        ConfigureInventory(modelBuilder);
        ConfigureFinance(modelBuilder);
        ConfigurePayroll(modelBuilder);
        ConfigureOperations(modelBuilder);
        ConfigurePOS(modelBuilder);
    }

    private static void ConfigureSecurity(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users", "public");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Username).IsRequired();
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.Email).HasDefaultValue(string.Empty);

            entity.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles", "public");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles", "public");
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
        });

        modelBuilder.Entity<UserBranchAccess>(entity =>
        {
            entity.ToTable("UserBranchAccesses", "public");
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new { x.UserId, x.BranchId }).IsUnique();
        });

        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("Branches", "public");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Code).IsRequired();
            entity.Property(x => x.Name).IsRequired();

            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.ToTable("SystemSettings", "public");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.SettingKey).IsRequired();
            entity.Property(x => x.SettingValue).IsRequired();
            entity.Property(x => x.Group).IsRequired();

            entity.HasIndex(x => x.SettingKey).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs", "public");
            entity.HasKey(x => x.Id);
        });
    }

    private static void ConfigureMasters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", "public");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Sku).IsRequired();
            entity.Property(x => x.Name).IsRequired();

            entity.Property(x => x.Barcode).HasDefaultValue(string.Empty);
            entity.Property(x => x.Brand).HasDefaultValue(string.Empty);
            entity.Property(x => x.Category).HasDefaultValue(string.Empty);
            entity.Property(x => x.Description).HasDefaultValue(string.Empty);
            entity.Property(x => x.Unit).HasDefaultValue(string.Empty);

            entity.Property(x => x.CostPrice).HasColumnType("numeric");
            entity.Property(x => x.SellPrice).HasColumnType("numeric");

            entity.HasIndex(x => x.Sku).IsUnique(false);
            entity.HasIndex(x => x.Barcode).IsUnique(false);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Vendor>(entity =>
        {
            entity.ToTable("Vendors", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("Warehouses", "public");
            entity.HasKey(x => x.Id);
        });
    }

    private static void ConfigureInventory(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockLedger>(entity =>
        {
            entity.ToTable("StockLedgers", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<StockCount>(entity =>
        {
            entity.ToTable("StockCounts", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<FifoLayer>(entity =>
        {
            entity.ToTable("FifoLayers", "public");
            entity.HasKey(x => x.Id);
        });
    }

    private static void ConfigureFinance(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.ToTable("BankAccounts", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<BankRecon>(entity =>
        {
            entity.ToTable("BankRecons", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<BankStatement>(entity =>
        {
            entity.ToTable("BankStatements", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<GLEntry>(entity =>
        {
            entity.ToTable("GLEntries", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<GLJournal>(entity =>
        {
            entity.ToTable("GLJournals", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<ChartOfAccount>(entity =>
        {
            entity.ToTable("ChartOfAccounts", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Vat>(entity =>
        {
            entity.ToTable("Vats", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<MpesaSettlement>(entity =>
        {
            entity.ToTable("MpesaSettlements", "public");
            entity.HasKey(x => x.Id);
        });
    }

    private static void ConfigurePayroll(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.ToTable("PayrollRuns", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Payslip>(entity =>
        {
            entity.ToTable("Payslips", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<StatutoryDeduction>(entity =>
        {
            entity.ToTable("StatutoryDeductions", "public");
            entity.HasKey(x => x.Id);
        });
    }

    private static void ConfigureOperations(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PosSale>(entity =>
        {
            entity.ToTable("PosSales", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<LoadingSheet>(entity =>
        {
            entity.ToTable("LoadingSheets", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<PickPackDispatch>(entity =>
        {
            entity.ToTable("PickPackDispatches", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<EtimsOutbox>(entity =>
        {
            entity.ToTable("EtimsOutbox", "public");
            entity.HasKey(x => x.Id);
        });
    }

    private static void ConfigurePOS(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<POSCustomer>(entity =>
        {
            entity.ToTable("POSCustomers", "public");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired();
            entity.Property(x => x.Code).IsRequired();
        });

        modelBuilder.Entity<POSProduct>(entity =>
        {
            entity.ToTable("POSProducts", "public");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Sku).IsRequired();
            entity.Property(x => x.Name).IsRequired();
            entity.HasMany(x => x.InventoryRecords).WithOne(x => x.Product);
            entity.HasMany(x => x.SaleItems).WithOne(x => x.Product);
            entity.HasMany(x => x.StockMoves).WithOne(x => x.Product);
        });

        modelBuilder.Entity<POSInventory>(entity =>
        {
            entity.ToTable("POSInventory", "public");
            entity.HasKey(x => new { x.StoreId, x.ProductId });
            entity.HasOne(x => x.Product).WithMany(x => x.InventoryRecords);
        });

        modelBuilder.Entity<POSSaleItem>(entity =>
        {
            entity.ToTable("POSSaleItems", "public");
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Product).WithMany(x => x.SaleItems);
        });

        modelBuilder.Entity<POSPayment>(entity =>
        {
            entity.ToTable("POSPayments", "public");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<POSStockMove>(entity =>
        {
            entity.ToTable("POSStockMoves", "public");
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Product).WithMany(x => x.StockMoves);
        });
    }
}