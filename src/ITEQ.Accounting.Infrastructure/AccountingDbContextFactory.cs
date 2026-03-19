using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ITEQ.Accounting.Infrastructure
{
    public class AccountingDbContextFactory : IDesignTimeDbContextFactory<AccountingDbContext>
    {
        public AccountingDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AccountingDbContext>();
            // Use a placeholder connection string; update as needed
            optionsBuilder.UseNpgsql("Host=localhost;Database=iteq;Username=postgres;Password=postgres");
            return new AccountingDbContext(optionsBuilder.Options);
        }
    }
}
