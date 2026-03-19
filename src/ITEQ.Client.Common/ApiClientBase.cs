using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ITEQ.Client.Common
{
    public abstract class ApiClientBase
    {
        protected readonly HttpClient _client;
        protected readonly string _baseUrl;

        protected ApiClientBase(string baseUrl)
        {
            _baseUrl = baseUrl;
            _client = new HttpClient { BaseAddress = new System.Uri(_baseUrl) };
        }

        protected async Task<T> GetAsync<T>(string endpoint)
        {
            var resp = await _client.GetAsync(endpoint);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json)!;
        }

        protected async Task PostAsync<T>(string endpoint, T data)
        {
            var content = new StringContent(JsonSerializer.Serialize(data), System.Text.Encoding.UTF8, "application/json");
            var resp = await _client.PostAsync(endpoint, content);
            resp.EnsureSuccessStatusCode();
        }
    }
}
