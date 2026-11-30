using System.Net;
using HN_GenerateProductDescriptionByName.Server.Services;
using Microsoft.Extensions.Configuration;

namespace HN_GenerateProductDescriptionByName.Tests
{
    // Внешние сервисы подменены обработчиком в памяти, сетевых запросов нет.
    public class HttpProductSourcesTests
    {
        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _body;

            public FakeHandler(string body, HttpStatusCode status = HttpStatusCode.OK)
            {
                _body = body;
                _status = status;
            }

            public Uri? Url { get; private set; }
            public string? SentBody { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                Url = request.RequestUri;
                if (request.Content is not null)
                    SentBody = await request.Content.ReadAsStringAsync(ct);
                return new HttpResponseMessage(_status) { Content = new StringContent(_body) };
            }
        }

        private static HttpProductSources Create(FakeHandler handler) =>
            new(new HttpClient(handler),
                new ServiceSettings(AppMode.Live, new Uri("http://search.test/"), new Uri("http://ml.test/base/"), "x"));

        [Fact]
        public async Task ProductNameCannotAddQueryParameters()
        {
            var handler = new FakeHandler("[\"Бумага\"]");

            await Create(handler).GetCategoriesAsync("a&b=1#c");

            Assert.Equal("http://ml.test/base/api/getCategoryListFromNameProduct?name=a%26b%3D1%23c",
                handler.Url!.AbsoluteUri);
        }

        [Fact]
        public async Task PageUrlIsPassedAsOneParameter()
        {
            var handler = new FakeHandler("text");

            await Create(handler).GetPageTextAsync("https://shop.test/item?id=1&ref=2");

            Assert.Equal("?url=https%3A%2F%2Fshop.test%2Fitem%3Fid%3D1%26ref%3D2", handler.Url!.Query);
        }

        [Fact]
        public async Task SearchParsesResults()
        {
            var handler = new FakeHandler("[{\"rank\":1,\"url\":\"https://shop.test\",\"title\":\"t\"}]");

            var results = await Create(handler).SearchAsync("запрос");

            Assert.Equal("https://shop.test", Assert.Single(results).Url);
            Assert.Contains("lang=RU&limit=5", handler.Url!.Query);
        }

        [Theory]
        [InlineData("\"\"", "")]
        [InlineData("\"80 г\"", "80 г")]
        [InlineData("80 г", "80 г")]
        public async Task AnswerMayBeJsonStringOrPlainText(string body, string expected)
        {
            var handler = new FakeHandler(body);

            Assert.Equal(expected, await Create(handler).GetAnswerAsync("страница", "Плотность"));
            Assert.Contains("\"context\":", handler.SentBody);
            Assert.Contains("\"productDetail\":", handler.SentBody);
        }

        [Theory]
        [InlineData("не JSON", HttpStatusCode.OK)]
        [InlineData("[]", HttpStatusCode.InternalServerError)]
        public async Task BadResponseBecomesSourceException(string body, HttpStatusCode status)
        {
            var sources = Create(new FakeHandler(body, status));

            await Assert.ThrowsAsync<SourceException>(() => sources.GetCategoriesAsync("x"));
        }

        private static ServiceSettings Settings(params (string Key, string Value)[] values) =>
            ServiceSettings.FromConfiguration(new ConfigurationBuilder()
                .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string>(v.Key, v.Value)))
                .Build());

        [Fact]
        public void NothingConfiguredMeansStubMode()
        {
            Assert.Equal(AppMode.Stub, Settings(("Services:SearchUrl", "")).Mode);
        }

        [Fact]
        public void EverythingConfiguredMeansLiveMode()
        {
            var settings = Settings(("Services:SearchUrl", "http://search.test:7000"),
                ("Services:MlUrl", "http://ml.test:5000"), ("ConnectionStrings:CustomDbContext", "server=db"));

            Assert.Equal(AppMode.Live, settings.Mode);
            Assert.Equal("http://ml.test:5000/", settings.MlUrl!.AbsoluteUri);
        }

        [Fact]
        public void PartialConfigurationIsAnError()
        {
            var error = Assert.Throws<InvalidOperationException>(
                () => Settings(("Services:MlUrl", "http://ml.test")));

            Assert.Contains("Services__SearchUrl", error.Message);
            Assert.Contains("ConnectionStrings__CustomDbContext", error.Message);
        }
    }
}
