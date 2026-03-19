using Microsoft.EntityFrameworkCore;
using ITEQ.Accounting.Domain.Entities;

namespace ITEQ.Accounting.Infrastructure
{
    public class AccountingDbContext : DbContext
    {
        public AccountingDbContext(DbContextOptions<AccountingDbContext> options) : base(options) { }

        public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
        public DbSet<GLJournal> GLJournals => Set<GLJournal>();
        public DbSet<GLEntry> GLEntries => Set<GLEntry>();
        public DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();
        public DbSet<PostingProfile> PostingProfiles => Set<PostingProfile>();
        public DbSet<PostingProfileLine> PostingProfileLines => Set<PostingProfileLine>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
            // AR/AP
            public DbSet<Customer> Customers => Set<Customer>();
            public DbSet<Vendor> Vendors => Set<Vendor>();
            public DbSet<ARInvoice> ARInvoices => Set<ARInvoice>();
            public DbSet<ARInvoiceLine> ARInvoiceLines => Set<ARInvoiceLine>();
            public DbSet<ARPayment> ARPayments => Set<ARPayment>();
            public DbSet<ARPaymentAllocation> ARPaymentAllocations => Set<ARPaymentAllocation>();
            public DbSet<ARCreditMemo> ARCreditMemos => Set<ARCreditMemo>();
            public DbSet<ARCreditMemoLine> ARCreditMemoLines => Set<ARCreditMemoLine>();
            public DbSet<APBill> APBills => Set<APBill>();
            public DbSet<APBillLine> APBillLines => Set<APBillLine>();
            public DbSet<APPayment> APPayments => Set<APPayment>();
            public DbSet<APPaymentAllocation> APPaymentAllocations => Set<APPaymentAllocation>();
            public DbSet<APVendorCredit> APVendorCredits => Set<APVendorCredit>();
            public DbSet<APVendorCreditLine> APVendorCreditLines => Set<APVendorCreditLine>();
            // Banking
            public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
            public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();
            public DbSet<BankStatement> BankStatements => Set<BankStatement>();
            public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();
            public DbSet<BankReconciliationSession> BankReconciliationSessions => Set<BankReconciliationSession>();
            public DbSet<BankReconciliationMatch> BankReconciliationMatches => Set<BankReconciliationMatch>();
            // Tax
            public DbSet<TaxCode> TaxCodes => Set<TaxCode>();
            public DbSet<TaxRate> TaxRates => Set<TaxRate>();
            // General Journal
            public DbSet<GeneralJournal> GeneralJournals => Set<GeneralJournal>();
            public DbSet<GeneralJournalLine> GeneralJournalLines => Set<GeneralJournalLine>();
            // Closing Period
            public DbSet<ClosingPeriod> ClosingPeriods => Set<ClosingPeriod>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<GLEntry>()
                .HasIndex(e => new { e.BranchId, e.EntryDate });
            modelBuilder.Entity<GLEntry>()
                .HasIndex(e => e.AccountId);
            modelBuilder.Entity<GLEntry>()
                .HasIndex(e => e.JournalId);
            modelBuilder.Entity<GLJournal>()
                .HasIndex(j => new { j.BranchId, j.PostedAt });
            modelBuilder.Entity<GLJournal>()
                .HasIndex(j => new { j.DocType, j.DocId });
        }
    }
}
