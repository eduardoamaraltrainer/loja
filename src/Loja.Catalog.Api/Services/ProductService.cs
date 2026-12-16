using Loja.Catalog.Api.Contracts;
using Loja.Catalog.Api.Data;
using Loja.Catalog.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Loja.Catalog.Api.Services;

public class ProductService(CatalogDbContext db)
{
    public async Task<List<ProductDto>> ListAsync(string? search, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term));
        }
        return await query.OrderBy(p => p.Name).Select(p => ToDto(p)).ToListAsync(ct);
    }

    public async Task<ProductDto?> GetAsync(int id, CancellationToken ct) =>
        await db.Products.AsNoTracking().Where(p => p.Id == id).Select(p => ToDto(p)).FirstOrDefaultAsync(ct);

    public async Task<ProductDto> CreateAsync(UpsertProductRequest req, CancellationToken ct)
    {
        var product = new Product { Name = req.Name.Trim() };
        Apply(product, req);
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return ToDto(product);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpsertProductRequest req, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct);
        if (product is null) return null;
        Apply(product, req);
        await db.SaveChangesAsync(ct);
        return ToDto(product);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct);
        if (product is null) return false;
        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static void Apply(Product product, UpsertProductRequest req)
    {
        product.Name = req.Name.Trim();
        product.Description = req.Description?.Trim() ?? string.Empty;
        product.Price = req.Price;
        product.Stock = req.Stock;
        product.ImageUrl = req.ImageUrl;
    }

    internal static ProductDto ToDto(Product p) => new(p.Id, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl);
}
