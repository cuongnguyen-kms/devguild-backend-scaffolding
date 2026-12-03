namespace Acme.Orders.Api;

internal static partial class StartupLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Application} {Version} in {Environment}")]
    public static partial void Starting(this ILogger logger, string application, string version, string environment);
}
