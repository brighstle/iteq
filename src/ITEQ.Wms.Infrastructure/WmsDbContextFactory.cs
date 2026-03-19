using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ITEQ.Wms.Infrastructure
{
    /// <summary>
    /// Design-time DbContext factory for EF Core migrations.
    /// Allows 'dotnet ef migrations' commands to work without full DI container.
    /// </summary>
    public class WmsDbContextFactory : IDesignTimeDbContextFactory<WmsDbContext>
    {
        public WmsDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<WmsDbContext>();

            // Use connection string from environment or default
            var connectionString = Environment.GetEnvironmentVariable("WMS_CONNECTION_STRING")
                ?? "Host=localhost;Database=iteq_wms;Username=iteq;Password=iteq";

            optionsBuilder.UseNpgsql(connectionString,
                options => options.MigrationsAssembly("ITEQ.Wms.Infrastructure"));

            return new WmsDbContext(optionsBuilder.Options);
        }
    }
}
