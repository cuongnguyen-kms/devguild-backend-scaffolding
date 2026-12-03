namespace Acme.Orders.Infrastructure.Idempotency;

public sealed class IdempotencyRecordEntity
{
    public required string Key { get; init; }

    public required string RequestHash { get; init; }

    public bool Completed { get; set; }

    public int StatusCode { get; set; }

    public string? ContentType { get; set; }

    public string? Location { get; set; }

    public string? ETag { get; set; }

    public string? Body { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
}
