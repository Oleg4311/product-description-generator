using Newtonsoft.Json;

namespace HN_GenerateProductDescriptionByName.Server.Services
{
    /// <summary>
    /// HTTP-клиент двух внешних сервисов, которых нет в этом репозитории:
    /// поискового (/google/search) и ML-сервиса (/api/...).
    /// </summary>
    public class HttpProductSources : IProductSources
    {
        private readonly HttpClient _http;
        private readonly Uri _searchUrl;
        private readonly Uri _mlUrl;

        public HttpProductSources(HttpClient http, ServiceSettings settings)
        {
            _http = http;
            _searchUrl = settings.SearchUrl ?? throw new InvalidOperationException("Services__SearchUrl не задан.");
            _mlUrl = settings.MlUrl ?? throw new InvalidOperationException("Services__MlUrl не задан.");
        }

        public async Task<IList<string>> GetCategoriesAsync(string productName, CancellationToken ct = default)
        {
            var url = new Uri(_mlUrl, "api/getCategoryListFromNameProduct?name=" + Uri.EscapeDataString(productName));
            var body = await SendAsync(new HttpRequestMessage(HttpMethod.Get, url), "определения категории", ct);
            return Parse<List<string>>(body, "определения категории");
        }

        public async Task<IList<SearchResult>> SearchAsync(string text, CancellationToken ct = default)
        {
            var url = new Uri(_searchUrl, "google/search?text=" + Uri.EscapeDataString(text) + "&lang=RU&limit=5");
            var body = await SendAsync(new HttpRequestMessage(HttpMethod.Get, url), "поиска", ct);
            return Parse<List<SearchResult>>(body, "поиска");
        }

        public Task<string> GetPageTextAsync(string pageUrl, CancellationToken ct = default)
        {
            var url = new Uri(_mlUrl, "api/getInfoFromUrl?url=" + Uri.EscapeDataString(pageUrl));
            return SendAsync(new HttpRequestMessage(HttpMethod.Get, url), "разбора страницы", ct);
        }

        public async Task<string> GetAnswerAsync(string pageText, string detailName, CancellationToken ct = default)
        {
            // Названия полей соответствуют контракту ML-сервиса: Context - характеристика, ProductDetail - текст страницы.
            var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_mlUrl, "api/getAnswerFromQuestion"))
            {
                Content = JsonContent.Create(new OtherClassFindProductDetails
                {
                    Context = detailName,
                    ProductDetail = pageText
                })
            };
            var body = (await SendAsync(request, "извлечения значения", ct)).Trim();

            // Сервис может отвечать как простым текстом, так и JSON-строкой.
            return body.StartsWith('"') ? Parse<string>(body, "извлечения значения").Trim() : body;
        }

        private async Task<string> SendAsync(HttpRequestMessage request, string service, CancellationToken ct)
        {
            try
            {
                using (request)
                using (var response = await _http.SendAsync(request, ct))
                {
                    if (!response.IsSuccessStatusCode)
                        throw new SourceException($"Сервис {service} ответил кодом {(int)response.StatusCode}.");
                    return await response.Content.ReadAsStringAsync(ct);
                }
            }
            catch (HttpRequestException e)
            {
                throw new SourceException($"Сервис {service} недоступен.", e);
            }
            catch (TaskCanceledException e) when (!ct.IsCancellationRequested)
            {
                throw new SourceException($"Сервис {service} не ответил вовремя.", e);
            }
        }

        private static T Parse<T>(string body, string service) where T : class
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(body)
                       ?? throw new SourceException($"Сервис {service} вернул пустой ответ.");
            }
            catch (JsonException e)
            {
                throw new SourceException($"Не удалось разобрать ответ сервиса {service}.", e);
            }
        }
    }
}
