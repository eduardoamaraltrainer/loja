using Loja.Catalog.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Loja.Catalog.Api.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        if (db.Database.IsRelational())
            await db.Database.MigrateAsync(ct);
        else
            await db.Database.EnsureCreatedAsync(ct);

        if (await db.Products.AnyAsync(ct))
            return;

        db.Products.AddRange(
            new Product { Name = "Caneca Moongy", Description = "Caneca de cerâmica 350ml.", Price = 9.90m, Stock = 50, ImageUrl = "https://picsum.photos/seed/caneca/400/300" },
            new Product { Name = "T-shirt Dev", Description = "T-shirt 100% algodão.", Price = 19.90m, Stock = 30, ImageUrl = "https://picsum.photos/seed/tshirt/400/300" },
            new Product { Name = "Teclado Mecânico", Description = "Switches brown, layout PT.", Price = 89.00m, Stock = 10, ImageUrl = "https://picsum.photos/seed/teclado/400/300" },
            new Product { Name = "Mochila Portátil", Description = "Para portáteis até 15\".", Price = 45.50m, Stock = 15, ImageUrl = "https://picsum.photos/seed/mochila/400/300" });
        await db.SaveChangesAsync(ct);
    }
}
