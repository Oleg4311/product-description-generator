using HN_GenerateProductDescriptionByName.Server.Models;
using HN_GenerateProductDescriptionByName.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace HN_GenerateProductDescriptionByName.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class SearchResultController : ControllerBase
    {
        public const int MaxQueryLength = 200;

        private readonly ProductDescriptionService _service;
        private readonly IProductSources _sources;
        private readonly IProductCatalog _catalog;
        private readonly ServiceSettings _settings;
        private readonly ILogger<SearchResultController> _logger;

        public SearchResultController(ProductDescriptionService service, IProductSources sources,
            IProductCatalog catalog, ServiceSettings settings, ILogger<SearchResultController> logger)
        {
            _service = service;
            _sources = sources;
            _catalog = catalog;
            _settings = settings;
            _logger = logger;
        }

        [HttpGet("Status")]
        public object Status() => new { mode = _settings.Mode.ToString().ToLowerInvariant() };

        [HttpGet("GetProductDetails")]
        public Task<List<ProductDetails>> GetProductDetails(CancellationToken ct) => _catalog.GetAllAsync(ct);

        [HttpGet("GetCategories")]
        public Task<List<string>> GetCategories(CancellationToken ct) => _catalog.GetCategoryNamesAsync(ct);

        [HttpGet("GetCategoryListFromNameProduct")]
        public async Task<ActionResult<IList<string>>> GetCategoryListFromNameProduct(string query, CancellationToken ct)
        {
            if (query.Length > MaxQueryLength)
                return TooLong();

            try
            {
                return Ok(await _sources.GetCategoriesAsync(query.Trim(), ct));
            }
            catch (SourceException e)
            {
                return SourceFailure(e);
            }
        }

        [HttpGet("GetSearchResult")]
        public async Task<ActionResult<ProductDescription>> GetSearchResult(string query, string? category,
            CancellationToken ct)
        {
            if (query.Length > MaxQueryLength)
                return TooLong();

            try
            {
                return await _service.DescribeAsync(query.Trim(), category, ct);
            }
            catch (SourceException e)
            {
                return SourceFailure(e);
            }
        }

        private ObjectResult TooLong() =>
            Problem($"Название длиннее {MaxQueryLength} символов.", statusCode: StatusCodes.Status400BadRequest);

        private ObjectResult SourceFailure(SourceException e)
        {
            _logger.LogError(e, "Ошибка внешнего сервиса");
            return Problem(e.Message, statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
