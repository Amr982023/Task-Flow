namespace TaskFlow.Application.Caching;

/// <summary>
/// Cache-Aside helper over IDistributedCache. Services decide what to cache and when to invalidate;
/// this class only adds the protections against a cache stampede:
/// a lock on cache miss (one caller rebuilds, the others wait and then read the fresh value)
/// and TTL jitter (keys created together do not all expire together).
/// </summary>
public interface ICacheService
{
    /// <summary>Returns the cached value or builds it with <paramref name="factory"/>. A null result is never cached.</summary>
    Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T?>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default) where T : class;

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
