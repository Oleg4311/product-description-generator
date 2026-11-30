using HN_GenerateProductDescriptionByName.Server;
using HN_GenerateProductDescriptionByName.Server.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace HN_GenerateProductDescriptionByName.Tests
{
    // Все данные в тестах вымышленные; сеть и БД не используются.
    public class ProductDescriptionServiceTests
    {
        private sealed class FakeSources : IProductSources
        {
            public List<string> Categories { get; } = new() { "Бумага" };
            public Dictionary<string, string> Pages { get; } = new();
            public HashSet<string> BrokenPages { get; } = new();
            public List<string> Questions { get; } = new();
            public string? SearchText { get; private set; }

            public Task<IList<string>> GetCategoriesAsync(string productName, CancellationToken ct = default) =>
                Task.FromResult<IList<string>>(Categories);

            public Task<IList<SearchResult>> SearchAsync(string text, CancellationToken ct = default)
            {
                SearchText = text;
                return Task.FromResult<IList<SearchResult>>(
                    Pages.Keys.Concat(BrokenPages).Select(url => new SearchResult { Url = url }).ToList());
            }

            public Task<string> GetPageTextAsync(string url, CancellationToken ct = default) =>
                BrokenPages.Contains(url)
                    ? throw new SourceException("страница не читается")
                    : Task.FromResult(Pages[url]);

            // Значение - то, что стоит после "Название=" в тексте страницы
            public Task<string> GetAnswerAsync(string pageText, string detailName, CancellationToken ct = default)
            {
                Questions.Add(detailName);
                var part = pageText.Split(';')
                    .FirstOrDefault(p => p.Trim().StartsWith(detailName + "=", StringComparison.OrdinalIgnoreCase));
                return Task.FromResult(part?.Split('=')[1] ?? string.Empty);
            }
        }

        private sealed class FakeCatalog : IProductCatalog
        {
            private readonly List<ProductDetails> _items = new[]
                {
                    ("Бумага", "Формат"), ("Бумага", "Плотность"), ("Бумага", "Цвет"), ("Бумага", "формат"),
                    ("Ручки", "Толщина")
                }
                .Select(x => new ProductDetails { PortalCategoryName = x.Item1, detailName = x.Item2 })
                .ToList();

            public Task<List<ProductDetails>> GetAllAsync(CancellationToken ct = default) => Task.FromResult(_items);

            public Task<List<string>> GetCategoryNamesAsync(CancellationToken ct = default) =>
                Task.FromResult(_items.Select(i => i.PortalCategoryName).Distinct().ToList());

            public Task<List<ProductDetails>> GetByCategoryAsync(string category, CancellationToken ct = default) =>
                Task.FromResult(_items.Where(i => i.PortalCategoryName == category).ToList());
        }

        private static ProductDescriptionService Create(IProductSources sources) =>
            new(sources, new FakeCatalog(), new ServiceSettings(AppMode.Live, null, null, null),
                NullLogger<ProductDescriptionService>.Instance);

        [Fact]
        public async Task AsksOnlyAboutCharacteristicsNamedOnThePage()
        {
            // Названия категории на странице нет - значения всё равно должны найтись
            var sources = new FakeSources();
            sources.Pages["https://a.test"] = "ФОРМАТ=А4; цена по запросу";

            var result = await Create(sources).DescribeAsync("товар");

            Assert.Equal(new[] { "Формат" }, sources.Questions);
            var found = Assert.Single(result.Characteristics);
            Assert.Equal("А4", found.Value);
        }

        [Fact]
        public async Task ChoosesTheSourceWithMostValues()
        {
            var sources = new FakeSources();
            sources.Pages["https://one.test"] = "Формат=А3; прочий текст";
            sources.Pages["https://three.test"] = "Формат=А4; Плотность=80; Цвет=белый";
            sources.Pages["https://two.test"] = "Формат=А5; Цвет=синий";

            var result = await Create(sources).DescribeAsync("товар");

            Assert.Equal("https://three.test", result.SourceUrl);
            Assert.Equal(3, result.Characteristics.Count);
            Assert.Equal("live", result.Mode);
        }

        [Fact]
        public async Task SkipsShortPagesAndEmptyAnswers()
        {
            var sources = new FakeSources();
            sources.Pages["https://short.test"] = "Цвет=1";
            sources.Pages["https://empty.test"] = "Цвет не указан на странице";

            var result = await Create(sources).DescribeAsync("товар");

            Assert.Empty(result.Characteristics);
            Assert.Null(result.SourceUrl);
            Assert.NotNull(result.Message);
            Assert.Single(sources.Questions);
        }

        [Fact]
        public async Task OneBrokenSourceDoesNotFailTheRequest()
        {
            var sources = new FakeSources();
            sources.BrokenPages.Add("https://broken.test");
            sources.Pages["https://ok.test"] = "Формат=А4; прочий текст";

            var result = await Create(sources).DescribeAsync("товар");

            Assert.Equal("https://ok.test", result.SourceUrl);
        }

        [Fact]
        public async Task FailsWhenEverySourceIsBroken()
        {
            var sources = new FakeSources();
            sources.BrokenPages.Add("https://broken.test");

            await Assert.ThrowsAsync<SourceException>(() => Create(sources).DescribeAsync("товар"));
        }

        [Fact]
        public async Task ChosenCategoryOverridesTheDetectedOne()
        {
            var sources = new FakeSources();
            sources.Pages["https://a.test"] = "Формат=А4; Толщина=0,5";

            var result = await Create(sources).DescribeAsync("товар", "Ручки");

            Assert.Equal("Ручки", result.Category);
            Assert.Equal("Толщина", Assert.Single(result.Characteristics).Name);
        }

        [Fact]
        public async Task UnknownCategoryDoesNotStartTheSearch()
        {
            var sources = new FakeSources();
            sources.Categories.Clear();

            var result = await Create(sources).DescribeAsync("товар");

            Assert.Null(result.Category);
            Assert.NotNull(result.Message);
            Assert.Null(sources.SearchText);
        }

        [Fact]
        public void SearchTextDropsSearchOperators()
        {
            Assert.Equal("~ купить Ручка синяя 05 характеристики описание",
                ProductDescriptionService.BuildSearchText("Ручка \"синяя\" 0-5*"));
        }
    }
}
