using System;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ITEQ.Server.Domain.Tests
{
    public class InventoryAdjustmentServiceTests
    {
        private ITEQDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<ITEQDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new ITEQDbContext(options);
        }

        [Fact]
        public async Task AdjustStock_PreventsNegative()
        {
            var db = CreateDbContext();
            var product = new Product { Name = "AdjTest", Sku = "ADJ-1" };
            db.Products.Add(product);
            await db.SaveChangesAsync();
            var service = new InventoryAdjustmentService(db);
            await service.AdjustStockAsync(product.Id, 5, "Initial");
            await service.AdjustStockAsync(product.Id, -3, "Remove");
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.AdjustStockAsync(product.Id, -3, "TooMuch"));
        }
    }
}
