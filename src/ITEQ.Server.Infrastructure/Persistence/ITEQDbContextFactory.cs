using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ITEQ.Server.Infrastructure.Persistence
{
    public class ITEQDbContextFactory : IDesignTimeDbContextFactory<ITEQDbContext>
    {
        public ITEQDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<ITEQDbContext>();
            // Default connection string for design-time tools (migrations)
            // Updated to use default PostgreSQL credentials
            optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=iteqdb;Username=postgres;Password=@Paulmaina1;Pooling=true;");
            return new ITEQDbContext(optionsBuilder.Options);
        }
    }
}
