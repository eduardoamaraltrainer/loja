using Loja.Catalog.Api.Contracts;
using Loja.Catalog.Api.Services;

namespace Loja.Catalog.Api.Tests;

public class ProductServiceTests
{
    [Fact]
    public async Task ListAsync_FiltersBySearchTerm_CaseInsensitive()
    {
        using var db = TestDb.Create();
        db.AddProduct("Caneca Azul");
        db.AddProduct("Teclado");
        var svc = new ProductService(db);

        var result = await svc.ListAsync("caneca", CancellationToken.None);

        Assert.Equal("Caneca Azul", Assert.Single(result).Name);
    }

    [Fact]
    public async Task CreateUpdateDelete_Roundtrip()
    {
        using var db = TestDb.Create();
        var svc = new ProductService(db);

        var created = await svc.CreateAsync(new UpsertProductRequest("  Mochila ", null, 30m, 4, null), CancellationToken.None);
        Assert.Equal("Mochila", created.Name);
        Assert.Equal(string.Empty, created.Description);

        var updated = await svc.UpdateAsync(created.Id, new UpsertProductRequest("Mochila XL", "Grande", 35m, 2, null), CancellationToken.None);
        Assert.Equal(35m, updated!.Price);

        Assert.True(await svc.DeleteAsync(created.Id, CancellationToken.None));
        Assert.Null(await svc.GetAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAndDelete_ReturnNotFound_ForUnknownId()
    {
        using var db = TestDb.Create();
        var svc = new ProductService(db);

        Assert.Null(await svc.UpdateAsync(1, new UpsertProductRequest("X Y", null, 1m, 1, null), CancellationToken.None));
        Assert.False(await svc.DeleteAsync(1, CancellationToken.None));
    }
}
