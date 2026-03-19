using System;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ITEQ.Server.Domain.Tests
{
    public class InventoryServiceTests
    {
        private ITEQDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<ITEQDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new ITEQDbContext(options);
        }

        [Fact]
        public async Task AddProductAndReceiveStock_StockOnHandIsCorrect()
        {
            var db = CreateDbContext();
            var service = new InventoryService(db);
            var product = new Product { Name = "Test Product", Sku = "SKU-1" };
            var pid = await service.AddProductAsync(product);
            await service.ReceiveStockAsync(pid, 10, 5.0m, "PO-1");
            await service.ReceiveStockAsync(pid, 5, 6.0m, "PO-2");
            var soh = await service.GetStockOnHandAsync(pid);
            Assert.Equal(15, soh);
        }

        [Fact]
        public async Task FifoLayers_AreOrderedByDate()
        {
            var db = CreateDbContext();
            var service = new InventoryService(db);
            var product = new Product { Name = "Test Product", Sku = "SKU-2" };
            var pid = await service.AddProductAsync(product);
            await service.ReceiveStockAsync(pid, 10, 5.0m, "PO-1");
            await Task.Delay(10); // ensure different timestamps
            await service.ReceiveStockAsync(pid, 5, 6.0m, "PO-2");
            var layers = await service.GetFifoLayersAsync(pid);
            Assert.Equal(2, layers.Count);
            Assert.True(layers[0].Date <= layers[1].Date);
        }
    }
}
