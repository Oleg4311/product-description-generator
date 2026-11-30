namespace HN_GenerateProductDescriptionByName.Server.Services
{
    /// <summary>Всё, что приложение получает извне: категории, поиск, текст страницы и ответы модели.</summary>
    public interface IProductSources
    {
        Task<IList<string>> GetCategoriesAsync(string productName, CancellationToken ct = default);

        Task<IList<SearchResult>> SearchAsync(string text, CancellationToken ct = default);

        Task<string> GetPageTextAsync(string url, CancellationToken ct = default);

        /// <summary>Значение характеристики из текста страницы; пустая строка - значение не найдено.</summary>
        Task<string> GetAnswerAsync(string pageText, string detailName, CancellationToken ct = default);
    }

    /// <summary>Внешний сервис недоступен или вернул то, что нельзя разобрать.</summary>
    public class SourceException : Exception
    {
        public SourceException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}
