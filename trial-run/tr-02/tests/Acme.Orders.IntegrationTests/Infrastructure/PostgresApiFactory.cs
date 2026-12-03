using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Acme.Orders.IntegrationTests.Infrastructure;

/// <summary>Starts the application on a PostgreSQL container and applies the migrations once.</summary>
public sealed class PostgresApiFactory : ApiFactory, IAsyncLifetime
{
    private readonly PostgreSqlContainer? container = Docker.IsAvailable ? new PostgreSqlBuilder("postgres:17").Build() : null;

    public override string ConnectionString => container?.GetConnectionString() ?? base.ConnectionString;

    public async Task InitializeAsync()
    {
        if (container is null)
        {
            return;
        }

        await container.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        if (container is not null)
        {
            await container.DisposeAsync();
        }
    }
}
