using HN_GenerateProductDescriptionByName.Server.Models;

namespace HN_GenerateProductDescriptionByName.Server.Services
{
    /// <summary>
    /// Название товара -> категория -> характеристики категории -> поиск страниц ->
    /// извлечение значений -> самый полный источник.
    /// </summary>
    public class ProductDescriptionService
    {
        /// <summary>Более короткий ответ разбора страницы считается пустым.</summary>
        private const int MinPageTextLength = 10;

        private static readonly string[] CharsToRemove = { "@", ";", "'", "\"", "+", "-", "*", "|" };

        private readonly IProductSources _sources;
        private readonly IProductCatalog _catalog;
        private readonly ServiceSettings _settings;
        private readonly ILogger<ProductDescriptionService> _logger;

        public ProductDescriptionService(IProductSources sources, IProductCatalog catalog,
            ServiceSettings settings, ILogger<ProductDescriptionService> logger)
        {
            _sources = sources;
            _catalog = catalog;
            _settings = settings;
            _logger = logger;
        }

        public async Task<ProductDescription> DescribeAsync(string productName, string? category = null,
            CancellationToken ct = default)
        {
            var categories = await _sources.GetCategoriesAsync(productName, ct);
            var currentCategory = string.IsNullOrWhiteSpace(category) ? categories.FirstOrDefault() : category;

            ProductDescription Result(IReadOnlyList<Characteristic> found, string? sourceUrl, string? message) =>
                new(productName, _settings.Mode.ToString().ToLowerInvariant(), currentCategory,
                    categories.ToList(), found, sourceUrl, message);

            ProductDescription Empty(string message) => Result(Array.Empty<Characteristic>(), null, message);

            if (currentCategory is null)
                return Empty("Категория не определена. Выберите её вручную.");

            var details = (await _catalog.GetByCategoryAsync(currentCategory, ct))
                .Select(d => d.detailName)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (details.Count == 0)
                return Empty("В справочнике нет характеристик для этой категории.");

            var searchResults = await _sources.SearchAsync(BuildSearchText(productName), ct);

            var best = new List<Characteristic>();
            string? bestUrl = null;
            var failed = 0;
            SourceException? lastError = null;

            foreach (var searchResult in searchResults)
            {
                try
                {
                    var found = await ReadSourceAsync(searchResult.Url, details, ct);
                    if (found.Count > best.Count)
                    {
                        best = found;
                        bestUrl = searchResult.Url;
                    }
                }
                catch (SourceException e)
                {
                    // Один неудачный источник не должен ронять весь запрос.
                    _logger.LogWarning(e, "Источник пропущен: {Url}", searchResult.Url);
                    failed++;
                    lastError = e;
                }
            }

            if (failed > 0 && failed == searchResults.Count)
                throw new SourceException("Ни один источник не удалось обработать. " + lastError!.Message, lastError);

            return best.Count > 0
                ? Result(best, bestUrl, null)
                : Empty("Значения характеристик в найденных источниках отсутствуют.");
        }

        private async Task<List<Characteristic>> ReadSourceAsync(string url, IEnumerable<string> details,
            CancellationToken ct)
        {
            var found = new List<Characteristic>();
            var pageText = await _sources.GetPageTextAsync(url, ct);
            if (pageText.Length < MinPageTextLength)
                return found;

            // Спрашиваем модель только о тех характеристиках, названия которых есть на странице.
            foreach (var detail in details.Where(d => pageText.Contains(d, StringComparison.OrdinalIgnoreCase)))
            {
                var value = await _sources.GetAnswerAsync(pageText, detail, ct);
                if (!string.IsNullOrWhiteSpace(value))
                    found.Add(new Characteristic(detail, value));
            }

            return found;
        }

        /// <summary>Убирает из названия товара символы, мешающие поисковому запросу.</summary>
        public static string CleanProductName(string productName) =>
            CharsToRemove.Aggregate(productName, (text, c) => text.Replace(c, string.Empty));

        public static string BuildSearchText(string productName) =>
            "~ купить " + CleanProductName(productName) + " характеристики описание";
    }
}
