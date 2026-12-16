using System.ComponentModel.DataAnnotations;

namespace Loja.Catalog.Api.Contracts;

public record ProductDto(int Id, string Name, string Description, decimal Price, int Stock, string? ImageUrl);

public record UpsertProductRequest(
    [property: Required, StringLength(200, MinimumLength = 2)] string Name,
    [property: StringLength(2000)] string? Description,
    [property: Range(0.01, 1_000_000)] decimal Price,
    [property: Range(0, 1_000_000)] int Stock,
    [property: Url, StringLength(500)] string? ImageUrl);

public record CreateOrderItem(int ProductId, int Quantity);

public record CreateOrderRequest(
    [property: Required, StringLength(200, MinimumLength = 2)] string CustomerName,
    [property: Required, EmailAddress] string CustomerEmail,
    [property: Required, MinLength(1)] List<CreateOrderItem> Items);

public record OrderItemDto(int ProductId, string ProductName, decimal UnitPrice, int Quantity);

public record OrderDto(int Id, string CustomerName, string CustomerEmail, DateTime CreatedAt, decimal Total, List<OrderItemDto> Items);
