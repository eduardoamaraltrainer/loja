namespace Loja.Web.Services;

public record ProductDto(int Id, string Name, string Description, decimal Price, int Stock, string? ImageUrl);

public class ProductForm
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "O nome é obrigatório.")]
    [System.ComponentModel.DataAnnotations.StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(2000)]
    public string? Description { get; set; }

    [System.ComponentModel.DataAnnotations.Range(0.01, 1_000_000, ErrorMessage = "Preço inválido.")]
    public decimal Price { get; set; }

    [System.ComponentModel.DataAnnotations.Range(0, 1_000_000, ErrorMessage = "Stock inválido.")]
    public int Stock { get; set; }

    [System.ComponentModel.DataAnnotations.Url(ErrorMessage = "URL inválido.")]
    public string? ImageUrl { get; set; }

    public static ProductForm From(ProductDto p) => new()
    {
        Name = p.Name, Description = p.Description, Price = p.Price, Stock = p.Stock, ImageUrl = p.ImageUrl,
    };
}

public record CreateOrderItem(int ProductId, int Quantity);
public record CreateOrderRequest(string CustomerName, string CustomerEmail, List<CreateOrderItem> Items);
public record OrderItemDto(int ProductId, string ProductName, decimal UnitPrice, int Quantity);
public record OrderDto(int Id, string CustomerName, string CustomerEmail, DateTime CreatedAt, decimal Total, List<OrderItemDto> Items);

public class CatalogApiException(string message) : Exception(message);
