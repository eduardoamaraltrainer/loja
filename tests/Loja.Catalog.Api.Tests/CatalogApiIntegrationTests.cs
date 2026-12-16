using System.Net;
using System.Net.Http.Json;
using Loja.Catalog.Api.Contracts;

namespace Loja.Catalog.Api.Tests;

public class CatalogApiIntegrationTests(CatalogApiFactory factory) : IClassFixture<CatalogApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_Endpoints_AreHealthy()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task GetProducts_ReturnsSeededCatalog()
    {
        var products = await _client.GetFromJsonAsync<List<ProductDto>>("/api/products");
        Assert.NotNull(products);
        Assert.NotEmpty(products);
    }

    [Fact]
    public async Task ProductCrud_Works()
    {
        var create = await _client.PostAsJsonAsync("/api/products",
            new UpsertProductRequest($"Teste {Guid.NewGuid():N}", "desc", 12.5m, 3, null));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await create.Content.ReadFromJsonAsync<ProductDto>())!;

        var update = await _client.PutAsJsonAsync($"/api/products/{created.Id}",
            new UpsertProductRequest(created.Name, "nova", 15m, 3, null));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/products/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/products/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithInvalidPayload_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new UpsertProductRequest("", null, -1m, 0, null));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_ReturnsCreated_AndCanBeRetrieved()
    {
        var product = await CreateProductAsync(stock: 5);

        var response = await _client.PostAsJsonAsync("/api/orders",
            new CreateOrderRequest("Ana", "ana@example.com", [new(product.Id, 2)]));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = (await response.Content.ReadFromJsonAsync<OrderDto>())!;

        var fetched = await _client.GetFromJsonAsync<OrderDto>($"/api/orders/{order.Id}");
        Assert.Equal(product.Price * 2, fetched!.Total);

        var after = await _client.GetFromJsonAsync<ProductDto>($"/api/products/{product.Id}");
        Assert.Equal(3, after!.Stock);
    }

    [Fact]
    public async Task CreateOrder_WithoutStock_Returns422()
    {
        var product = await CreateProductAsync(stock: 1);

        var response = await _client.PostAsJsonAsync("/api/orders",
            new CreateOrderRequest("Ana", "ana@example.com", [new(product.Id, 5)]));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private async Task<ProductDto> CreateProductAsync(int stock)
    {
        var response = await _client.PostAsJsonAsync("/api/products",
            new UpsertProductRequest($"P {Guid.NewGuid():N}", null, 10m, stock, null));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductDto>())!;
    }
}
