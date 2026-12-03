namespace Acme.Orders.Application.Common;

public enum IdempotencyOutcome
{
    /// <summary>The key is new. The caller runs the operation and then completes the record.</summary>
    Started,

    /// <summary>The key was used with the same request and the stored response is returned.</summary>
    Replay,

    /// <summary>The key was used with a different request body.</summary>
    Mismatch,

    /// <summary>The same key is being processed by another call.</summary>
    InProgress,
}

public sealed record StoredResponse(int StatusCode, string? Location, string Body);

public sealed record IdempotencyResult(IdempotencyOutcome Outcome, StoredResponse? Response);

/// <summary>Stores idempotency keys, a hash of the request and the response for 24 hours.</summary>
public interface IIdempotencyStore
{
    Task<IdempotencyResult> BeginAsync(string key, string requestHash, CancellationToken cancellationToken);

    Task CompleteAsync(string key, StoredResponse response, CancellationToken cancellationToken);

    Task AbandonAsync(string key, CancellationToken cancellationToken);

    Task<int> RemoveExpiredAsync(CancellationToken cancellationToken);
}
