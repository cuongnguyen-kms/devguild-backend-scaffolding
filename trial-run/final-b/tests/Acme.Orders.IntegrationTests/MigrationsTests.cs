using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests;

public sealed class MigrationsTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [DockerFact]
    public async Task Migrations_apply_to_an_empty_database()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;

        var pending = await database.GetPendingMigrationsAsync();
        var applied = await database.GetAppliedMigrationsAsync();

        Assert.Empty(pending);
        Assert.NotEmpty(applied);
    }
}
