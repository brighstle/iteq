using System;
using System.IO;
using System.Threading.Tasks;
using ITEQ.Client.POS.Data;
using ITEQ.Client.POS.Models;
using Xunit;

namespace ITEQ.Client.POS.Tests
{
    public class PosDbTests
    {
        [Fact]
        public async Task CanAddAndRetrieveUnsyncedSale()
        {
            var dbPath = Path.GetTempFileName();
            var db = new PosDb(dbPath);
            var sale = new Sale
            {
                Date = System.DateTime.UtcNow,
                Total = 100,
                Reference = "TEST-1",
                Items = { new SaleItem { ProductId = System.Guid.NewGuid(), Quantity = 2, Price = 50 } }
            };
            await db.AddSaleAsync(sale);
            var unsynced = await db.GetUnsyncedSalesAsync();
            Assert.Single(unsynced);
            Assert.Equal(sale.Reference, unsynced[0].Reference);
            File.Delete(dbPath);
        }
    }
}
