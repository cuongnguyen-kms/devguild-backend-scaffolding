using Acme.Orders.Application.Common;

namespace Acme.Orders.Api;

public static partial class Seeding
{
    /// <summary>
    /// Runs the development seeder. It runs only in Development. When the database is not reachable the
    /// service still starts and logs a warning, so liveness works and readiness reports the database as down.
    /// </summary>
    public static async Task SeedDevelopmentDataAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue("Seed:Enabled", true))
        {
            return;
        }

        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(CancellationToken.None);
        }
#pragma warning disable CA1031 // Startup must not fail because the development database is down.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogSeedSkipped(app.Logger, exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Development seed skipped: the database is not reachable ({ExceptionType})")]
    private static partial void LogSeedSkipped(ILogger logger, string exceptionType);
}
