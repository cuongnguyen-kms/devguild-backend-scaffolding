namespace Acme.Orders.Api.Logging;

internal static partial class StartupLog
{
    public static void LogStartup(this WebApplication app)
    {
        var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
        Starting(app.Logger, "Acme.Orders.Api", version, app.Environment.EnvironmentName);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Application} {Version} in {Environment}")]
    private static partial void Starting(ILogger logger, string application, string version, string environment);
}
