using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace ITEQ.Server.API.Tests
{
    public class ErpApiSmokeTests : IClassFixture<ApiTestFixture>
    {
        private readonly HttpClient _client;
        public ErpApiSmokeTests(ApiTestFixture fixture) => _client = fixture.Client;

        [Fact]
        public async Task CanAddCustomerAndOrder()
        {
            var customer = new { Name = "ERP Test Customer", Email = "erp@demo.com", Phone = "123456" };
            var cResp = await _client.PostAsJsonAsync("/api/erp/customers", customer);
            cResp.EnsureSuccessStatusCode();
            var cid = await cResp.Content.ReadFromJsonAsync<Guid>();
            var order = new { CustomerId = cid, Date = System.DateTime.UtcNow, Total = 200, Reference = "ERP-ORDER-1", Items = new[] { new { ProductId = System.Guid.NewGuid(), Quantity = 2, Price = 100 } } };
            var oResp = await _client.PostAsJsonAsync("/api/erp/orders", order);
            oResp.EnsureSuccessStatusCode();
            var oid = await oResp.Content.ReadFromJsonAsync<Guid>();
            Assert.NotEqual(Guid.Empty, cid);
            Assert.NotEqual(Guid.Empty, oid);
        }
    }
}
