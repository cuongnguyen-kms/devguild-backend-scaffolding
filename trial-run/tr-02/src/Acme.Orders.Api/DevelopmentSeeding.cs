using Acme.Orders.Application.Common;

namespace Acme.Orders.Api;

internal static class DevelopmentSeeding
{
    /// <summary>Runs the seeder in Development only, when <c>Seed:Enabled</c> is true. A failure is logged and does not stop the service.</summary>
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
#pragma warning disable CA1031 // The service must start when the database is down.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            app.Logger.SeedSkipped(exception.GetType().Name);
        }
    }
}
