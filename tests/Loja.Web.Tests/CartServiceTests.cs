using Loja.Web.Services;

namespace Loja.Web.Tests;

public class CartServiceTests
{
    private static ProductDto P(int id, decimal price = 10m, int stock = 5) => new(id, $"P{id}", "", price, stock, null);

    [Fact]
    public void Add_AccumulatesQuantity_AndTotals()
    {
        var cart = new CartService();
        cart.Add(P(1, 2.5m));
        cart.Add(P(1, 2.5m), 2);
        cart.Add(P(2, 10m));

        Assert.Equal(4, cart.Count);
        Assert.Equal(17.5m, cart.Total);
    }

    [Fact]
    public void Add_IsCappedByStock()
    {
        var cart = new CartService();
        cart.Add(P(1, stock: 2), 5);
        Assert.Equal(2, cart.Count);
    }

    [Fact]
    public void Add_IgnoresOutOfStockProducts()
    {
        var cart = new CartService();
        cart.Add(P(1, stock: 0));
        Assert.Empty(cart.Lines);
    }

    [Fact]
    public void SetQuantity_Zero_RemovesLine()
    {
        var cart = new CartService();
        cart.Add(P(1));
        cart.SetQuantity(1, 0);
        Assert.Empty(cart.Lines);
    }

    [Fact]
    public void Changed_IsRaised_OnMutations()
    {
        var cart = new CartService();
        var raised = 0;
        cart.Changed += () => raised++;

        cart.Add(P(1));
        cart.SetQuantity(1, 3);
        cart.Remove(1);
        cart.Clear();

        Assert.Equal(4, raised);
    }

    [Fact]
    public void ToOrderItems_MapsLines()
    {
        var cart = new CartService();
        cart.Add(P(7), 3);
        var item = Assert.Single(cart.ToOrderItems());
        Assert.Equal(new CreateOrderItem(7, 3), item);
    }
}
