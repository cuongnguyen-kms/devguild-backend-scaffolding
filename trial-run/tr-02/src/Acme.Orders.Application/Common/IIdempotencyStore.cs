namespace Acme.Orders.Application.Common;

public enum IdempotencyOutcome
{
    /// <summary>No record existed. An in-progress record was written. The handler may run.</summary>
    Started,

    /// <summary>A completed record with the same request hash exists. Replay its response.</summary>
    Replay,

    /// <summary>A record with the same key and a different request hash exists.</summary>
    HashMismatch,

    /// <summary>A record with the same key and hash is still in progress.</summary>
    InProgress,
}

public sealed record StoredResponse(int StatusCode, IReadOnlyDictionary<string, string> Headers, byte[] Body);

public sealed record IdempotencyBeginResult(IdempotencyOutcome Outcome, StoredResponse? Response);

public interface IIdempotencyStore
{
    Task<IdempotencyBeginResult> BeginAsync(string key, string requestHash, CancellationToken cancellationToken);

    Task CompleteAsync(string key, StoredResponse response, CancellationToken cancellationToken);

    Task AbandonAsync(string key, CancellationToken cancellationToken);
}
