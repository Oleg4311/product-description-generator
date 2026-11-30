namespace HN_GenerateProductDescriptionByName.Server.Services
{
    /// <summary>
    /// СИНТЕТИЧЕСКИЕ данные демо-режима. Придуманы для показа интерфейса и тестов,
    /// не являются данными организаторов и не описывают реальные товары.
    /// </summary>
    internal static class StubData
    {
        public sealed record Category(string Name, string[] Keywords, (string Detail, string Value)[] Details);

        public static readonly Category[] Categories =
        {
            new("Бумага офисная", new[] { "бумаг" }, new[]
            {
                ("Формат", "А4"), ("Плотность", "80 г/м2"), ("Количество листов", "500"), ("Цвет", "Белый")
            }),
            new("Ноутбуки", new[] { "ноутбук", "laptop" }, new[]
            {
                ("Диагональ экрана", "15,6 дюйма"), ("Объем оперативной памяти", "16 ГБ"),
                ("Объем накопителя", "512 ГБ"), ("Вес", "1,7 кг")
            }),
            new("Ручки канцелярские", new[] { "ручк" }, new[]
            {
                ("Тип", "Шариковая"), ("Цвет чернил", "Синий"), ("Толщина линии", "0,5 мм")
            })
        };
    }

    public class StubProductCatalog : IProductCatalog
    {
        private static readonly List<ProductDetails> All = StubData.Categories
            .SelectMany((category, categoryIndex) => category.Details.Select((detail, detailIndex) => new ProductDetails
            {
                Id = (categoryIndex + 1) * 100 + detailIndex,
                detailId = (categoryIndex + 1) * 100 + detailIndex,
                detailName = detail.Detail,
                PortalCategoryId = categoryIndex + 1,
                PortalCategoryName = category.Name,
                CategoryDataType = "Строка"
            }))
            .ToList();

        public Task<List<ProductDetails>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult(All.ToList());

        public Task<List<string>> GetCategoryNamesAsync(CancellationToken ct = default) =>
            Task.FromResult(StubData.Categories.Select(c => c.Name).ToList());

        public Task<List<ProductDetails>> GetByCategoryAsync(string category, CancellationToken ct = default) =>
            Task.FromResult(All.Where(p => p.PortalCategoryName == category).ToList());
    }

    /// <summary>Заглушка внешних сервисов: ни одного сетевого запроса, всё берётся из <see cref="StubData"/>.</summary>
    public class StubProductSources : IProductSources
    {
        private const string UrlPrefix = "https://example.invalid/stub/";

        public Task<IList<string>> GetCategoriesAsync(string productName, CancellationToken ct = default)
        {
            var matched = StubData.Categories
                .Where(c => c.Keywords.Any(k => productName.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            // Если название не распознано, категорию не угадываем - пользователь выберет её сам.
            IList<string> result = matched.Count == 0
                ? new List<string>()
                : matched.Concat(StubData.Categories.Except(matched)).Select(c => c.Name).ToList();
            return Task.FromResult(result);
        }

        public Task<IList<SearchResult>> SearchAsync(string text, CancellationToken ct = default)
        {
            // Две "страницы" на каждую категорию: неполная и полная.
            IList<SearchResult> results = StubData.Categories
                .SelectMany((_, index) => new[] { "partial", "full" }.Select((kind, rank) => new SearchResult
                {
                    Rank = rank + 1,
                    Url = $"{UrlPrefix}{index}/{kind}",
                    Title = "Синтетическая страница"
                }))
                .ToList();
            return Task.FromResult(results);
        }

        public Task<string> GetPageTextAsync(string url, CancellationToken ct = default)
        {
            if (!url.StartsWith(UrlPrefix, StringComparison.Ordinal))
                return Task.FromResult(string.Empty);

            var parts = url[UrlPrefix.Length..].Split('/');
            var details = StubData.Categories[int.Parse(parts[0])].Details;
            var shown = parts[1] == "full" ? details : details.Take(1).ToArray();
            return Task.FromResult(string.Join('\n', shown.Select(d => $"{d.Detail}: {d.Value}")));
        }

        public Task<string> GetAnswerAsync(string pageText, string detailName, CancellationToken ct = default)
        {
            var prefix = detailName + ": ";
            var line = pageText.Split('\n').FirstOrDefault(l => l.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(line is null ? string.Empty : line[prefix.Length..]);
        }
    }
}
