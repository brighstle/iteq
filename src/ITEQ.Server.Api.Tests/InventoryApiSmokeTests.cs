using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace ITEQ.Server.API.Tests
{
    public class InventoryApiSmokeTests : IClassFixture<ApiTestFixture>
    {
        private readonly HttpClient _client;
        public InventoryApiSmokeTests(ApiTestFixture fixture) => _client = fixture.Client;

        [Fact]
        public async Task CanAddProductAndStock()
        {
            var product = new { Name = "SmokeTest", SKU = "SMOKE-1" };
            var pid = await _client.PostAsJsonAsync("/api/inventory/products", product);
            pid.EnsureSuccessStatusCode();
            var id = await pid.Content.ReadFromJsonAsync<Guid>();
            var stockResp = await _client.PostAsJsonAsync("/api/inventory/stockin", new { ProductId = id, Quantity = 10, Cost = 5.0, Reference = "Smoke" });
            stockResp.EnsureSuccessStatusCode();
            var stockId = await stockResp.Content.ReadFromJsonAsync<Guid>();
            var soh = await _client.GetFromJsonAsync<int>($"/api/inventory/stock/{id}");
            Assert.Equal(10, soh);
        }
    }
}
