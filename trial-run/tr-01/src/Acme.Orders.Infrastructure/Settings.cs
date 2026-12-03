using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Infrastructure;

public sealed class DatabaseSettings
{
    public const string SectionName = "Database";

    /// <summary>Database provider (D01). "PostgreSQL" is the only provider wired in this scaffold.</summary>
    [Required]
    public string Provider { get; init; } = string.Empty;

    /// <summary>Connection string. A secret: it comes from user secrets, .env or the secret store.</summary>
    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Range(1, 600)]
    public int CommandTimeoutSeconds { get; init; }
}

public sealed class WorkerSettings
{
    public const string SectionName = "Worker";

    [Range(1, 1440)]
    public int IntervalMinutes { get; init; }

    [Range(0, 10)]
    public int MaxRetries { get; init; }
}

public sealed class ExternalReferenceSettings
{
    public const string SectionName = "ExternalReference";

    [Required]
    [Url]
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>Credential for the external system. A secret: it comes from user secrets, .env or the secret store.</summary>
    public string? ApiKey { get; init; }
}
