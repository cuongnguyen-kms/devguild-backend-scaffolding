using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Infrastructure.Settings;

public sealed class DatabaseSettings
{
    public const string SectionName = "Database";

    [Required]
    public required string Provider { get; init; }

    [Required]
    public required string ConnectionString { get; init; }

    [Range(1, 300)]
    public required int CommandTimeoutSeconds { get; init; }
}

public sealed class WorkerSettings
{
    public const string SectionName = "Worker";

    [Range(1, 86400)]
    public required int IntervalSeconds { get; init; }

    [Range(0, 10)]
    public required int MaxRetries { get; init; }
}

public sealed class ExternalReferenceSettings
{
    public const string SectionName = "ExternalReference";

    [Required]
    [Url]
    public required string BaseUrl { get; init; }

    [Range(1, 120)]
    public required int TimeoutSeconds { get; init; }
}
