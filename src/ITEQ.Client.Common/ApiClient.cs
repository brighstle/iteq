using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;

namespace ITEQ.Client.Common
{
    public class ApiClient
    {
        private readonly HttpClient _client;
        private readonly string _baseUrl;
        private string _token;

        public ApiClient()
        {
            _baseUrl = ReadBaseUrl();
            _client = new HttpClient { BaseAddress = new System.Uri(_baseUrl) };
        }

        private string ReadBaseUrl()
        {
            var configPath = "C:\\ProgramData\\ITEQ\\client.json";
            if (!File.Exists(configPath))
                return "http://localhost:5401";
            var json = File.ReadAllText(configPath);
            var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("baseUrl").GetString() ?? "http://localhost:5401";
        }

        public void SetToken(string token)
        {
            _token = token;
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<HttpResponseMessage> PostAsync(string endpoint, object data)
        {
            try
            {
                string serialized = JsonSerializer.Serialize(data);
                var content = new StringContent(serialized, System.Text.Encoding.UTF8, "application/json");
                return await _client.PostAsync(endpoint, content);
            }
            catch (JsonException jsonEx)
            {
                throw new InvalidOperationException($"Failed to serialize request: {jsonEx.Message}", jsonEx);
            }
            catch (HttpRequestException httpEx)
            {
                throw new InvalidOperationException($"Failed to send HTTP request: {httpEx.Message}", httpEx);
            }
        }

        public async Task<HttpResponseMessage> PostAsync(string endpoint, HttpContent content)
        {
            return await _client.PostAsync(endpoint, content);
        }

        public async Task<HttpResponseMessage> PutAsync(string endpoint, HttpContent content)
        {
            return await _client.PutAsync(endpoint, content);
        }

        public async Task<HttpResponseMessage> DeleteAsync(string endpoint)
        {
            return await _client.DeleteAsync(endpoint);
        }

        public async Task<HttpResponseMessage> GetAsync(string endpoint)
        {
            return await _client.GetAsync(endpoint);
        }
    }
}