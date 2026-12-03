using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Infrastructure.Persistence;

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
