namespace Loja.Web.Services;

public record CartLine(ProductDto Product, int Quantity)
{
    public decimal Subtotal => Product.Price * Quantity;
}

/// <summary>Carrinho por circuito Blazor (scoped).</summary>
public class CartService
{
    private readonly Dictionary<int, CartLine> _lines = [];

    public event Action? Changed;

    public IReadOnlyCollection<CartLine> Lines => _lines.Values;
    public int Count => _lines.Values.Sum(l => l.Quantity);
    public decimal Total => _lines.Values.Sum(l => l.Subtotal);

    public void Add(ProductDto product, int quantity = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        var current = _lines.TryGetValue(product.Id, out var line) ? line.Quantity : 0;
        var newQty = Math.Min(current + quantity, product.Stock);
        if (newQty <= 0) return;
        _lines[product.Id] = new CartLine(product, newQty);
        Changed?.Invoke();
    }

    public void SetQuantity(int productId, int quantity)
    {
        if (!_lines.TryGetValue(productId, out var line)) return;
        if (quantity <= 0)
            _lines.Remove(productId);
        else
            _lines[productId] = line with { Quantity = Math.Min(quantity, line.Product.Stock) };
        Changed?.Invoke();
    }

    public void Remove(int productId)
    {
        if (_lines.Remove(productId)) Changed?.Invoke();
    }

    public void Clear()
    {
        _lines.Clear();
        Changed?.Invoke();
    }

    public List<CreateOrderItem> ToOrderItems() =>
        _lines.Values.Select(l => new CreateOrderItem(l.Product.Id, l.Quantity)).ToList();
}
