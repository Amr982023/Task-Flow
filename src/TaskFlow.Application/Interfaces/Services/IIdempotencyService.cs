namespace TaskFlow.Application.Interfaces.Services;

public enum IdempotencyOutcome
{
    /// <summary>First time this key is seen: run the operation.</summary>
    Proceed,

    /// <summary>The same request already finished: return the stored response.</summary>
    Replay,

    /// <summary>The same key is still being processed by another request.</summary>
    InProgress,

    /// <summary>The key was used before with a different request.</summary>
    RequestMismatch
}

public sealed record IdempotencyBeginResult(IdempotencyOutcome Outcome, int? StatusCode = null, string? Body = null);

public interface IIdempotencyService
{
    Task<IdempotencyBeginResult> BeginAsync(int userId, string key, string requestHash, CancellationToken cancellationToken = default);

    /// <summary>Stores the response so a retry with the same key returns it.</summary>
    Task CompleteAsync(int userId, string key, int statusCode, string? responseBody, CancellationToken cancellationToken = default);

    /// <summary>Forgets the key (the operation failed), so the client can retry.</summary>
    Task ReleaseAsync(int userId, string key, CancellationToken cancellationToken = default);
}
