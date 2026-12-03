using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Infrastructure.Integrations;

public sealed class WorkerSettings
{
    public const string SectionName = "Worker";

    [Range(1, 86400)]
    public required int IntervalSeconds { get; init; }

    [Range(1, 10)]
    public required int MaxAttempts { get; init; }
}
