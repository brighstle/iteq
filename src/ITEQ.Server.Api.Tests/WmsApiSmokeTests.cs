using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace ITEQ.Server.API.Tests
{
    public class WmsApiSmokeTests : IClassFixture<ApiTestFixture>
    {
        private readonly HttpClient _client;
        public WmsApiSmokeTests(ApiTestFixture fixture) => _client = fixture.Client;

        [Fact]
        public async Task CanAddWarehouseAndBin()
        {
            var warehouse = new { Name = "Main Warehouse", Code = "MAIN" };
            var widResp = await _client.PostAsJsonAsync("/api/wms/warehouses", warehouse);
            widResp.EnsureSuccessStatusCode();
            var wid = await widResp.Content.ReadFromJsonAsync<Guid>();
            var bin = new { WarehouseId = wid, Name = "A1" };
            var bidResp = await _client.PostAsJsonAsync("/api/wms/bins", bin);
            bidResp.EnsureSuccessStatusCode();
            var bid = await bidResp.Content.ReadFromJsonAsync<Guid>();
            Assert.NotEqual(Guid.Empty, wid);
            Assert.NotEqual(Guid.Empty, bid);
        }
    }
}
