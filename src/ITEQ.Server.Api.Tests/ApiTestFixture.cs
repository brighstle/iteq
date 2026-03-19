using System;
using System.Net.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ITEQ.Server.API.Tests
{
    public class ApiTestFixture : IDisposable
    {
        public HttpClient Client { get; }
        private readonly WebApplicationFactory<Program> _factory;

        public ApiTestFixture()
        {
            _factory = new WebApplicationFactory<Program>();
            Client = _factory.CreateClient();
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }
}
