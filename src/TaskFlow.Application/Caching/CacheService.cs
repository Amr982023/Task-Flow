using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskFlow.Application.Settings;

namespace TaskFlow.Application.Caching;

public sealed class CacheService : ICacheService
{
    private const int LockStripes = 64;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // A fixed set of locks (chosen by key hash) keeps memory bounded: no per-key cleanup needed.
    private readonly SemaphoreSlim[] _locks = Enumerable
        .Range(0, LockStripes)
        .Select(_ => new SemaphoreSlim(1, 1))
        .ToArray();

    private readonly IDistributedCache _cache;
    private readonly CacheSettings _settings;
    private readonly ILogger<CacheService> _logger;

    public CacheService(IDistributedCache cache, IOptions<CacheSettings> settings, ILogger<CacheService> logger)
    {
        _cache = cache;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T?>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default) where T : class
    {
        if (!_settings.Enabled) return await factory(cancellationToken);

        var fullKey = BuildKey(key);

        // 1) cache hit
        var cached = await TryGetAsync<T>(fullKey, cancellationToken);
        if (cached is not null) return cached;

        // 2) miss: only one caller per key rebuilds the value
        var gate = _locks[(int)((uint)fullKey.GetHashCode() % LockStripes)];
        await gate.WaitAsync(cancellationToken);
        try
        {
            // 3) double-check: someone may have filled the cache while we waited
            cached = await TryGetAsync<T>(fullKey, cancellationToken);
            if (cached is not null) return cached;

            // 4) still empty: load from the database and store with TTL + jitter
            var value = await factory(cancellationToken);
            if (value is not null) await TrySetAsync(fullKey, value, ttl, cancellationToken);
            return value;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled) return;

        try
        {
            await _cache.RemoveAsync(BuildKey(key), cancellationToken);
        }
        catch (Exception ex)
        {
            // The cache must never break a request. The TTL is the safety net if a removal fails.
            _logger.LogWarning(ex, "Cache remove failed for key {Key}", key);
        }
    }

    private string BuildKey(string key) => $"{_settings.KeyPrefix}:{key}";

    private async Task<T?> TryGetAsync<T>(string fullKey, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var json = await _cache.GetStringAsync(fullKey, cancellationToken);
            return json is null ? null : JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache read failed for key {Key}", fullKey);
            return null;
        }
    }

    private async Task TrySetAsync<T>(string fullKey, T value, TimeSpan? ttl, CancellationToken cancellationToken)
    {
        try
        {
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = WithJitter(ttl ?? TimeSpan.FromMinutes(_settings.DefaultTtlMinutes))
            };

            await _cache.SetStringAsync(fullKey, JsonSerializer.Serialize(value, JsonOptions), options, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache write failed for key {Key}", fullKey);
        }
    }

    private TimeSpan WithJitter(TimeSpan ttl)
    {
        var extraSeconds = ttl.TotalSeconds * _settings.JitterPercent / 100.0 * Random.Shared.NextDouble();
        return ttl + TimeSpan.FromSeconds(extraSeconds);
    }
}
