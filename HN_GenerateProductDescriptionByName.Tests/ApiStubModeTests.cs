using System.Net;
using System.Text.Json;
using HN_GenerateProductDescriptionByName.Server;
using Microsoft.AspNetCore.Builder;

namespace HN_GenerateProductDescriptionByName.Tests
{
    // Приложение целиком в демо-режиме на настоящем Kestrel (локальный порт); данные синтетические.
    // TestServer из .NET 6 не годится: на более новой среде выполнения он не умеет отдавать JSON.
    public class ApiStubModeTests : IClassFixture<ApiStubModeTests.StubApp>
    {
        public sealed class StubApp : IAsyncLifetime
        {
            private WebApplication? _app;

            public HttpClient Client { get; } = new(new HttpClientHandler { UseProxy = false });

            public async Task InitializeAsync()
            {
                _app = Program.BuildApp(new[]
                {
                    "--urls=http://127.0.0.1:0",
                    // Настройки машины разработчика не должны включать боевой режим в тестах
                    "--Services:SearchUrl=",
                    "--Services:MlUrl=",
                    "--ConnectionStrings:CustomDbContext="
                });
                await _app.StartAsync();
                Client.BaseAddress = new Uri(_app.Urls.First());
            }

            public async Task DisposeAsync()
            {
                Client.Dispose();
                if (_app is not null)
                    await _app.DisposeAsync();
            }
        }

        private readonly HttpClient _client;

        public ApiStubModeTests(StubApp app)
        {
            _client = app.Client;
        }

        private async Task<JsonElement> GetJson(string url)
        {
            var response = await _client.GetAsync(url);
            response.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        }

        [Fact]
        public async Task StatusReportsStubMode()
        {
            Assert.Equal("stub", (await GetJson("/SearchResult/Status")).GetProperty("mode").GetString());
        }

        [Fact]
        public async Task SearchReturnsMarkedSyntheticCharacteristics()
        {
            var result = await GetJson("/SearchResult/GetSearchResult?query=" + Uri.EscapeDataString("Бумага А4"));

            Assert.Equal("stub", result.GetProperty("mode").GetString());
            Assert.Equal("Бумага офисная", result.GetProperty("category").GetString());
            Assert.Equal(4, result.GetProperty("characteristics").GetArrayLength());
            Assert.StartsWith("https://example.invalid/", result.GetProperty("sourceUrl").GetString());
        }

        [Fact]
        public async Task UnknownProductAsksForCategoryAndThenUsesIt()
        {
            var unknown = await GetJson("/SearchResult/GetSearchResult?query=xyz");
            Assert.Equal(JsonValueKind.Null, unknown.GetProperty("category").ValueKind);
            Assert.Equal(0, unknown.GetProperty("characteristics").GetArrayLength());

            var chosen = await GetJson("/SearchResult/GetSearchResult?query=xyz&category=" +
                                       Uri.EscapeDataString("Ноутбуки"));
            Assert.Equal(4, chosen.GetProperty("characteristics").GetArrayLength());
        }

        [Fact]
        public async Task CatalogEndpointsAnswer()
        {
            Assert.Equal(3, (await GetJson("/SearchResult/GetCategories")).GetArrayLength());
            Assert.Equal(11, (await GetJson("/SearchResult/GetProductDetails")).GetArrayLength());
        }

        [Theory]
        [InlineData("/SearchResult/GetSearchResult")]
        [InlineData("/SearchResult/GetSearchResult?query=%20")]
        public async Task EmptyQueryIsRejected(string url)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync(url)).StatusCode);
        }

        [Fact]
        public async Task TooLongQueryIsRejected()
        {
            var response = await _client.GetAsync("/SearchResult/GetSearchResult?query=" + new string('a', 201));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
