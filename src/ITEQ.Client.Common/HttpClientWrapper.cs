using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;

namespace ITEQ.Client.Common
{
    public class HttpClientWrapper
    {
        private readonly HttpClient _client;
        private string? _token;
        private string _baseUrl;

        public HttpClientWrapper()
        {
            var configPath = "C:/ProgramData/ITEQ/client.json";
            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                var config = JsonSerializer.Deserialize<ClientConfig>(json);
                _baseUrl = config?.BaseUrl ?? "http://localhost:5000";
            }
            else
            {
                _baseUrl = "http://localhost:5000";
            }
            _client = new HttpClient { BaseAddress = new Uri(_baseUrl) };
        }

        public void SetToken(string token)
        {
            _token = token;
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<HttpResponseMessage> PostAsync(string url, HttpContent content)
        {
            return await _client.PostAsync(url, content);
        }

        public async Task<HttpResponseMessage> GetAsync(string url)
        {
            return await _client.GetAsync(url);
        }

        public async Task<T?> GetJsonAsync<T>(string url)
        {
            var resp = await _client.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }

        public async Task<T?> PostJsonAsync<T>(string url, object data)
        {
            var content = new StringContent(JsonSerializer.Serialize(data), System.Text.Encoding.UTF8, "application/json");
            var resp = await _client.PostAsync(url, content);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }

        private class ClientConfig
        {
            public string? BaseUrl { get; set; }
        }
    }
}
