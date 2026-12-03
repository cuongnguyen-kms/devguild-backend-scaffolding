using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Seeding;

public static partial class SeedingExtensions
{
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
#pragma warning disable CA1031 // The service must still start when the database is down.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogSeedSkipped(app.Logger, exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Development seeding was skipped: {ExceptionType}")]
    private static partial void LogSeedSkipped(ILogger logger, string exceptionType);
}
