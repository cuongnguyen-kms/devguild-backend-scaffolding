namespace Acme.Orders.Infrastructure.Idempotency;

internal enum IdempotencyState
{
    InProgress = 0,
    Completed = 1,
}

internal sealed class IdempotencyRecord
{
    public required string Key { get; init; }

    public required string RequestHash { get; init; }

    public IdempotencyState State { get; set; }

    public int? StatusCode { get; set; }

    public string? HeadersJson { get; set; }

    public byte[]? Body { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
}
