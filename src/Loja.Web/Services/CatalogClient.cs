using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace Loja.Web.Services;

public interface ICatalogClient
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search = null, CancellationToken ct = default);
    Task<ProductDto?> GetProductAsync(int id, CancellationToken ct = default);
    Task<ProductDto> CreateProductAsync(ProductForm form, CancellationToken ct = default);
    Task UpdateProductAsync(int id, ProductForm form, CancellationToken ct = default);
    Task DeleteProductAsync(int id, CancellationToken ct = default);
    Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default);
}

public class CatalogClient(HttpClient http) : ICatalogClient
{
    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search = null, CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(search) ? "api/products" : $"api/products?search={Uri.EscapeDataString(search)}";
        return await http.GetFromJsonAsync<List<ProductDto>>(url, ct) ?? [];
    }

    public async Task<ProductDto?> GetProductAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<ProductDto>(ct);
    }

    public async Task<ProductDto> CreateProductAsync(ProductForm form, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/products", form, ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<ProductDto>(ct))!;
    }

    public async Task UpdateProductAsync(int id, ProductForm form, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync($"api/products/{id}", form, ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task DeleteProductAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/products/{id}", ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/orders", request, ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<OrderDto>(ct))!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;

        string? detail = null;
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
            detail = problem?.Detail ?? problem?.Title;
        }
        catch (System.Text.Json.JsonException)
        {
            // corpo sem ProblemDetails
        }
        throw new CatalogApiException(detail ?? $"Erro na API de catálogo ({(int)response.StatusCode}).");
    }
}
