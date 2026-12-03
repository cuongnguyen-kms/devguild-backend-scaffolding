using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests;

public class MigrationsTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [DockerFact]
    public async Task Migrations_apply_to_an_empty_database()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = await db.Database.GetPendingMigrationsAsync();
        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Empty(pending);
        Assert.Contains(applied, m => m.EndsWith("_InitialCreate", StringComparison.Ordinal));
        Assert.Contains(applied, m => m.EndsWith("_AddIdempotencyRecords", StringComparison.Ordinal));
        Assert.Contains(applied, m => m.EndsWith("_AddProduct", StringComparison.Ordinal));
    }

    [Fact]
    public void Unsupported_database_provider_fails_in_the_infrastructure_switch_only()
    {
        using var other = new ApiFactory().WithWebHostBuilder(b => b.UseSetting("Database:Provider", "Unknown"));
        using var scope = other.Services.CreateScope();

        var exception = Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<AppDbContext>());

        Assert.Contains("Unsupported database provider", exception.Message, StringComparison.Ordinal);
    }
}
