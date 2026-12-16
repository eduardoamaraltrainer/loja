using Loja.Catalog.Api.Contracts;
using Loja.Catalog.Api.Services;

namespace Loja.Catalog.Api.Endpoints;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/api/products").WithTags("Products");

        products.MapGet("/", (string? search, ProductService svc, CancellationToken ct) => svc.ListAsync(search, ct));

        products.MapGet("/{id:int}", async (int id, ProductService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } p ? Results.Ok(p) : Results.NotFound());

        products.MapPost("/", async (UpsertProductRequest req, ProductService svc, CancellationToken ct) =>
        {
            var created = await svc.CreateAsync(req, ct);
            return Results.Created($"/api/products/{created.Id}", created);
        });

        products.MapPut("/{id:int}", async (int id, UpsertProductRequest req, ProductService svc, CancellationToken ct) =>
            await svc.UpdateAsync(id, req, ct) is { } p ? Results.Ok(p) : Results.NotFound());

        products.MapDelete("/{id:int}", async (int id, ProductService svc, CancellationToken ct) =>
            await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound());

        var orders = app.MapGroup("/api/orders").WithTags("Orders");

        orders.MapPost("/", async (CreateOrderRequest req, OrderService svc, CancellationToken ct) =>
        {
            try
            {
                var order = await svc.CreateAsync(req, ct);
                return Results.Created($"/api/orders/{order.Id}", order);
            }
            catch (OrderException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
            }
        });

        orders.MapGet("/{id:int}", async (int id, OrderService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } o ? Results.Ok(o) : Results.NotFound());

        return app;
    }
}
