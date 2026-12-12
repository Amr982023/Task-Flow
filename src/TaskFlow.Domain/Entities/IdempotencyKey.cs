namespace TaskFlow.Domain.Entities;

/// <summary>
/// Remembers a request that carried an Idempotency-Key header (composite key: UserId + Key).
/// The row is inserted before the operation runs (the unique key blocks concurrent duplicates).
/// ResponseStatusCode stays null while the request is still in progress.
/// </summary>
public class IdempotencyKey
{
    private IdempotencyKey() { }

    public int UserId { get; private set; }
    public string Key { get; private set; } = null!;
    public string RequestHash { get; private set; } = null!;
    public int? ResponseStatusCode { get; private set; }
    public string? ResponseBody { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    public bool IsCompleted => ResponseStatusCode.HasValue;

    public static IdempotencyKey Start(int userId, string key, string requestHash, DateTime utcNow, TimeSpan lifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestHash);

        return new IdempotencyKey
        {
            UserId = userId,
            Key = key,
            RequestHash = requestHash,
            CreatedAt = utcNow,
            ExpiresAt = utcNow.Add(lifetime)
        };
    }

    public void Complete(int statusCode, string? responseBody)
    {
        ResponseStatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public bool IsExpired(DateTime utcNow) => ExpiresAt <= utcNow;

    public bool MatchesRequest(string requestHash) => string.Equals(RequestHash, requestHash, StringComparison.Ordinal);
}
