using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace ITEQ.Server.API.Tests
{
    public class PosApiSmokeTests : IClassFixture<ApiTestFixture>
    {
        private readonly HttpClient _client;
        public PosApiSmokeTests(ApiTestFixture fixture) => _client = fixture.Client;

        [Fact]
        public async Task CanAddAndSyncSale()
        {
            var sale = new
            {
                Date = System.DateTime.UtcNow,
                Total = 100,
                Reference = "POS-TEST-1",
                Items = new[] { new { ProductId = System.Guid.NewGuid(), Quantity = 2, Price = 50 } }
            };
            var resp = await _client.PostAsJsonAsync("/api/pos/sales", sale);
            resp.EnsureSuccessStatusCode();
            var id = await resp.Content.ReadFromJsonAsync<Guid>();
            var unsynced = await _client.GetFromJsonAsync<Guid[]>($"/api/pos/sales/unsynced");
            Assert.Contains(id, unsynced);
            var markResp = await _client.PostAsJsonAsync("/api/pos/sales/mark-synced", new[] { id });
            markResp.EnsureSuccessStatusCode();
        }
    }
}
