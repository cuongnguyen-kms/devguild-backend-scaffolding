using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Acme.Orders.IntegrationTests.Support;

public sealed class PostgresApiFactory : ApiFactory, IAsyncLifetime
{
    private readonly PostgreSqlContainer? _db = Docker.IsAvailable ? new PostgreSqlBuilder("postgres:17").Build() : null;

    public override string ConnectionString => _db?.GetConnectionString() ?? base.ConnectionString;

    public async Task InitializeAsync()
    {
        if (_db is null)
        {
            return;
        }

        await _db.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        if (_db is not null)
        {
            await _db.DisposeAsync();
        }
    }
}
