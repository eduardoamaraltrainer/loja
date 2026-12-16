using Loja.Catalog.Api.Data;
using Loja.Catalog.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Loja.Catalog.Api.Tests;

internal static class TestDb
{
    public static CatalogDbContext Create()
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new CatalogDbContext(options);
    }

    public static Product AddProduct(this CatalogDbContext db, string name = "Produto", decimal price = 10m, int stock = 5)
    {
        var p = new Product { Name = name, Price = price, Stock = stock };
        db.Products.Add(p);
        db.SaveChanges();
        return p;
    }
}
