namespace Acme.Orders.Application.Common;

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> FindAsync(string key, CancellationToken cancellationToken);

    Task<bool> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken);

    Task CompleteAsync(string key, IdempotencyRecord response, CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);

    Task<int> DeleteExpiredAsync(CancellationToken cancellationToken);
}

public sealed record IdempotencyRecord(
    string Key,
    string RequestHash,
    bool Completed,
    int StatusCode,
    string? ContentType,
    string? Location,
    string? ETag,
    byte[]? Body);
