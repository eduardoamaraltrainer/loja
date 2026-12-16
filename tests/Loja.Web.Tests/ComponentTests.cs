using Bunit;
using Loja.Web.Components.Pages;
using Loja.Web.Components.Shared;
using Loja.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Loja.Web.Tests;

public class ComponentTests : BunitContext
{
    private sealed class FakeCatalog(IReadOnlyList<ProductDto> products) : ICatalogClient
    {
        public Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search = null, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ProductDto>>(products
                .Where(p => search is null || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList());
        public Task<ProductDto?> GetProductAsync(int id, CancellationToken ct = default) => Task.FromResult(products.FirstOrDefault(p => p.Id == id));
        public Task<ProductDto> CreateProductAsync(ProductForm form, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateProductAsync(int id, ProductForm form, CancellationToken ct = default) => throw new NotSupportedException();
        public Task DeleteProductAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FailingCatalog : ICatalogClient
    {
        public Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search = null, CancellationToken ct = default) => throw new HttpRequestException("down");
        public Task<ProductDto?> GetProductAsync(int id, CancellationToken ct = default) => throw new HttpRequestException("down");
        public Task<ProductDto> CreateProductAsync(ProductForm form, CancellationToken ct = default) => throw new HttpRequestException("down");
        public Task UpdateProductAsync(int id, ProductForm form, CancellationToken ct = default) => throw new HttpRequestException("down");
        public Task DeleteProductAsync(int id, CancellationToken ct = default) => throw new HttpRequestException("down");
        public Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default) => throw new HttpRequestException("down");
    }

    [Fact]
    public void ProductCard_ShowsEsgotado_WhenNoStock()
    {
        var cut = Render<ProductCard>(p => p.Add(x => x.Product, new ProductDto(1, "Caneca", "d", 9.9m, 0, null)));

        Assert.Contains("Esgotado", cut.Markup);
        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void ProductCard_InvokesOnAdd()
    {
        ProductDto? added = null;
        var product = new ProductDto(1, "Caneca", "d", 9.9m, 3, null);
        var cut = Render<ProductCard>(p => p
            .Add(x => x.Product, product)
            .Add(x => x.OnAdd, (ProductDto pr) => added = pr));

        cut.Find("button").Click();

        Assert.Equal(product, added);
    }

    [Fact]
    public void Home_ListsProducts_AndAddsToCart()
    {
        var cart = new CartService();
        Services.AddSingleton(cart);
        Services.AddSingleton<ICatalogClient>(new FakeCatalog([new(1, "Caneca", "", 5m, 2, null), new(2, "Teclado", "", 80m, 1, null)]));

        var cut = Render<Home>();

        Assert.Equal(2, cut.FindAll("article.card").Count);
        cut.FindAll("button")[0].Click();
        Assert.Equal(1, cart.Count);
        Assert.Contains("adicionado ao carrinho", cut.Markup);
    }

    [Fact]
    public void Home_ShowsError_WhenApiUnavailable()
    {
        Services.AddSingleton(new CartService());
        Services.AddSingleton<ICatalogClient>(new FailingCatalog());

        var cut = Render<Home>();

        Assert.Contains("Não foi possível carregar os produtos", cut.Markup);
    }
}
