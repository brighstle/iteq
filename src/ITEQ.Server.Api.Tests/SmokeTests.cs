using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace ITEQ.Server.Api.Tests
{
    public class SmokeTests
    {
        private readonly HttpClient _client;
        public SmokeTests()
        {
            // Assumes API is running at http://localhost:5401
            _client = new HttpClient { BaseAddress = new System.Uri("http://localhost:5401/") };
        }

        [Fact]
        public async Task Health_ReturnsOk()
        {
            var resp = await _client.GetAsync("health");
            resp.EnsureSuccessStatusCode();
        }

        [Fact]
        public async Task Version_ReturnsVersion()
        {
            var resp = await _client.GetAsync("version");
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadFromJsonAsync<dynamic>();
            Assert.NotNull(json.version);
        }

        [Fact]
        public async Task Auth_Login_ReturnsToken()
        {
            var resp = await _client.PostAsJsonAsync("auth/login", new { Username = "admin", Password = "admin123" });
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadFromJsonAsync<dynamic>();
            Assert.NotNull(json.token);
        }
    }
}
