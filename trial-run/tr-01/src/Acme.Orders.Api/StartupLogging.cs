namespace Acme.Orders.Api;

internal static partial class StartupLogging
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Application} {Version} in {Environment}")]
    public static partial void LogStarting(this ILogger logger, string application, string version, string environment);
}
