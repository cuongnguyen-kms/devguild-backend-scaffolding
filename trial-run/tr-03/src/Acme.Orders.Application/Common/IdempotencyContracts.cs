namespace Acme.Orders.Application.Common;

public sealed record StoredResponse(int StatusCode, string? ContentType, string? Location, string? ETag, string Body);

public enum IdempotencyOutcome
{
    Started,
    Replay,
    HashMismatch,
    InProgress,
}

public sealed record IdempotencyBeginResult(IdempotencyOutcome Outcome, StoredResponse? Response = null);

public interface IIdempotencyStore
{
    Task<IdempotencyBeginResult> BeginAsync(string key, string requestHash, CancellationToken cancellationToken);

    Task CompleteAsync(string key, StoredResponse response, CancellationToken cancellationToken);

    Task AbandonAsync(string key, CancellationToken cancellationToken);
}
