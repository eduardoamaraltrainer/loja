using Loja.Catalog.Api.Contracts;
using Loja.Catalog.Api.Data;
using Loja.Catalog.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Loja.Catalog.Api.Services;

public class OrderException(string message) : Exception(message);

public class OrderService(CatalogDbContext db)
{
    public async Task<OrderDto> CreateAsync(CreateOrderRequest req, CancellationToken ct)
    {
        if (req.Items.Count == 0)
            throw new OrderException("A encomenda tem de ter pelo menos um artigo.");
        if (req.Items.Any(i => i.Quantity <= 0))
            throw new OrderException("A quantidade tem de ser maior que zero.");

        var lines = req.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(i => i.Quantity) })
            .ToList();

        var ids = lines.Select(l => l.ProductId).ToList();
        var products = await db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var order = new Order { CustomerName = req.CustomerName.Trim(), CustomerEmail = req.CustomerEmail.Trim() };
        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
                throw new OrderException($"Produto {line.ProductId} não existe.");
            if (product.Stock < line.Quantity)
                throw new OrderException($"Stock insuficiente para '{product.Name}' (disponível: {product.Stock}).");

            product.Stock -= line.Quantity;
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = line.Quantity,
            });
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return ToDto(order);
    }

    public async Task<OrderDto?> GetAsync(int id, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, ct);
        return order is null ? null : ToDto(order);
    }

    private static OrderDto ToDto(Order o) => new(
        o.Id, o.CustomerName, o.CustomerEmail, o.CreatedAt, o.Total,
        o.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)).ToList());
}
