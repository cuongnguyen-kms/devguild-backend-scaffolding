namespace Acme.Orders.Infrastructure.Idempotency;

public sealed class IdempotencyRecordEntity
{
    public required string Key { get; set; }

    public required string RequestHash { get; set; }

    public bool Completed { get; set; }

    public int StatusCode { get; set; }

    public string? ContentType { get; set; }

    public string? Location { get; set; }

    public string? ETag { get; set; }

    public byte[]? Body { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
