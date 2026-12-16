using Loja.Catalog.Api.Contracts;
using Loja.Catalog.Api.Services;

namespace Loja.Catalog.Api.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateAsync_DecrementsStock_AndComputesTotal()
    {
        using var db = TestDb.Create();
        var caneca = db.AddProduct("Caneca", 9.90m, 10);
        var tshirt = db.AddProduct("T-shirt", 20m, 3);
        var svc = new OrderService(db);

        var order = await svc.CreateAsync(new CreateOrderRequest("Ana", "ana@example.com",
            [new(caneca.Id, 2), new(tshirt.Id, 1)]), CancellationToken.None);

        Assert.Equal(39.80m, order.Total);
        Assert.Equal(2, order.Items.Count);
        Assert.Equal(8, caneca.Stock);
        Assert.Equal(2, tshirt.Stock);
    }

    [Fact]
    public async Task CreateAsync_MergesDuplicateLines()
    {
        using var db = TestDb.Create();
        var p = db.AddProduct(stock: 5);
        var svc = new OrderService(db);

        var order = await svc.CreateAsync(new CreateOrderRequest("Rui", "rui@example.com",
            [new(p.Id, 1), new(p.Id, 2)]), CancellationToken.None);

        var item = Assert.Single(order.Items);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(2, p.Stock);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenStockInsufficient()
    {
        using var db = TestDb.Create();
        var p = db.AddProduct(stock: 1);
        var svc = new OrderService(db);

        var ex = await Assert.ThrowsAsync<OrderException>(() =>
            svc.CreateAsync(new CreateOrderRequest("Rui", "rui@example.com", [new(p.Id, 2)]), CancellationToken.None));

        Assert.Contains("Stock insuficiente", ex.Message);
        Assert.Equal(1, p.Stock);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenProductMissing()
    {
        using var db = TestDb.Create();
        var svc = new OrderService(db);

        await Assert.ThrowsAsync<OrderException>(() =>
            svc.CreateAsync(new CreateOrderRequest("Rui", "rui@example.com", [new(999, 1)]), CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateAsync_Throws_WhenQuantityInvalid(int quantity)
    {
        using var db = TestDb.Create();
        var p = db.AddProduct();
        var svc = new OrderService(db);

        await Assert.ThrowsAsync<OrderException>(() =>
            svc.CreateAsync(new CreateOrderRequest("Rui", "rui@example.com", [new(p.Id, quantity)]), CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_ReturnsNull_WhenNotFound()
    {
        using var db = TestDb.Create();
        Assert.Null(await new OrderService(db).GetAsync(42, CancellationToken.None));
    }
}
