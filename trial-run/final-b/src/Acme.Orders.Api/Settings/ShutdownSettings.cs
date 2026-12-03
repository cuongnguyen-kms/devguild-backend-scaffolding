using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class ShutdownSettings
{
    public const string SectionName = "Shutdown";

    [Range(1, 300)]
    public required int TimeoutSeconds { get; init; }
}
