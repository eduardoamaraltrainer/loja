using Loja.Catalog.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Loja.Catalog.Api.Tests;

/// <summary>
/// Arranca a API em memória. Se a variável TEST_POSTGRES_CONNECTION estiver definida
/// (como na pipeline), usa PostgreSQL real; caso contrário usa EF InMemory.
/// </summary>
public class CatalogApiFactory : WebApplicationFactory<Program>
{
    public static string? PostgresConnection => Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        if (PostgresConnection is { Length: > 0 } cs)
        {
            builder.UseSetting("ConnectionStrings:CatalogDb", cs);
            return;
        }

        builder.ConfigureServices(services =>
        {
            var toRemove = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<CatalogDbContext>) ||
                d.ServiceType == typeof(IDbContextOptionsConfiguration<CatalogDbContext>)).ToList();
            foreach (var d in toRemove) services.Remove(d);

            var dbName = $"catalog-tests-{Guid.NewGuid()}";
            services.AddDbContext<CatalogDbContext>(o => o.UseInMemoryDatabase(dbName));
        });
    }
}
