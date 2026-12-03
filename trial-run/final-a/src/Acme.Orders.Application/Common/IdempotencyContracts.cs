namespace Acme.Orders.Application.Common;

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken);

    Task<bool> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken);

    Task CompleteAsync(string key, IdempotencyRecord response, CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);
}

public sealed record IdempotencyRecord(
    string Key,
    string RequestHash,
    bool Completed,
    int StatusCode,
    string? ContentType,
    string? Location,
    string? ETag,
    string? Body,
    DateTimeOffset ExpiresAt);
