using Microsoft.EntityFrameworkCore;

namespace HN_GenerateProductDescriptionByName.Server.Services
{
    /// <summary>Справочник характеристик по категориям (таблица AppProductDetails).</summary>
    public interface IProductCatalog
    {
        Task<List<ProductDetails>> GetAllAsync(CancellationToken ct = default);

        Task<List<string>> GetCategoryNamesAsync(CancellationToken ct = default);

        Task<List<ProductDetails>> GetByCategoryAsync(string category, CancellationToken ct = default);
    }

    public class DbProductCatalog : IProductCatalog
    {
        private readonly CustomDbContext _context;

        public DbProductCatalog(CustomDbContext context)
        {
            _context = context;
        }

        public Task<List<ProductDetails>> GetAllAsync(CancellationToken ct = default) =>
            _context.ProductDetails.AsNoTracking().ToListAsync(ct);

        public Task<List<string>> GetCategoryNamesAsync(CancellationToken ct = default) =>
            _context.ProductDetails.Select(p => p.PortalCategoryName).Distinct().OrderBy(n => n).ToListAsync(ct);

        public Task<List<ProductDetails>> GetByCategoryAsync(string category, CancellationToken ct = default) =>
            _context.ProductDetails.AsNoTracking().Where(p => p.PortalCategoryName == category).ToListAsync(ct);
    }
}
