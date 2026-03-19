using Microsoft.EntityFrameworkCore;
using ITEQ.POS.Domain;

namespace ITEQ.POS.Infrastructure
{
    public class PosDbContext : DbContext
    {
        public PosDbContext(DbContextOptions<PosDbContext> options) : base(options) { }

        public DbSet<PosTerminal> PosTerminals => Set<PosTerminal>();
        public DbSet<PosShift> PosShifts => Set<PosShift>();
        public DbSet<PosSale> PosSales => Set<PosSale>();
        public DbSet<PosSaleLine> PosSaleLines => Set<PosSaleLine>();
        public DbSet<PosPayment> PosPayments => Set<PosPayment>();
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PosTerminal>().HasIndex(t => new { t.BranchId, t.Code }).IsUnique();
            modelBuilder.Entity<PosShift>().HasIndex(s => s.TerminalId);
            modelBuilder.Entity<PosSale>().HasIndex(s => new { s.BranchId, s.TerminalId, s.ReceiptNo });
            modelBuilder.Entity<PosSaleLine>().HasIndex(l => l.SaleId);
            modelBuilder.Entity<PosPayment>().HasIndex(p => p.SaleId);
            modelBuilder.Entity<OutboxMessage>().HasIndex(o => o.Status);
        }
    }
}
