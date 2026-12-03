namespace Acme.Orders.Application.Common;

public sealed record IdempotencyRecord(
    string Key,
    string RequestHash,
    bool Completed,
    int StatusCode,
    string? ContentType,
    string? Location,
    string? ETag,
    string? Body);

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken);

    Task<bool> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken);

    Task CompleteAsync(
        string key,
        int statusCode,
        string? contentType,
        string? location,
        string? eTag,
        string body,
        CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
