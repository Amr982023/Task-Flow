using NSubstitute;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TaskFlow.Application.Caching;
using TaskFlow.Application.Settings;

namespace TaskFlow.UnitTests.Application;

public class CacheServiceTests
{
    public sealed record Sample(string Value);

    private static CacheService CreateService(CacheSettings? settings = null)
        => new(
            new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
            Options.Create(settings ?? new CacheSettings()),
            NullLogger<CacheService>.Instance);

    [Fact]
    public async Task Second_read_comes_from_the_cache()
    {
        var cache = CreateService();
        var calls = 0;

        Task<Sample?> Factory(CancellationToken _) { calls++; return Task.FromResult<Sample?>(new Sample("db")); }

        var first = await cache.GetOrCreateAsync("k", Factory);
        var second = await cache.GetOrCreateAsync("k", Factory);

        first.Should().Be(second);
        calls.Should().Be(1);
    }

    [Fact]
    public async Task Concurrent_misses_rebuild_the_value_only_once()
    {
        var cache = CreateService();
        var calls = 0;

        async Task<Sample?> SlowFactory(CancellationToken _)
        {
            Interlocked.Increment(ref calls);
            await Task.Delay(100);
            return new Sample("db");
        }

        // 20 requests arrive together after the key expired: only one may hit the database.
        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => cache.GetOrCreateAsync("hot", SlowFactory)));

        calls.Should().Be(1);
        results.Should().OnlyContain(r => r!.Value == "db");
    }

    [Fact]
    public async Task Remove_forces_the_next_read_to_rebuild()
    {
        var cache = CreateService();
        var calls = 0;

        Task<Sample?> Factory(CancellationToken _) { calls++; return Task.FromResult<Sample?>(new Sample("db")); }

        await cache.GetOrCreateAsync("k", Factory);
        await cache.RemoveAsync("k");
        await cache.GetOrCreateAsync("k", Factory);

        calls.Should().Be(2);
    }

    [Fact]
    public async Task A_null_result_is_not_cached()
    {
        var cache = CreateService();
        var calls = 0;

        Task<Sample?> Factory(CancellationToken _) { calls++; return Task.FromResult<Sample?>(null); }

        await cache.GetOrCreateAsync("missing", Factory);
        await cache.GetOrCreateAsync("missing", Factory);

        calls.Should().Be(2);
    }

    [Fact]
    public async Task When_the_cache_is_disabled_every_read_goes_to_the_source()
    {
        var cache = CreateService(new CacheSettings { Enabled = false });
        var calls = 0;

        Task<Sample?> Factory(CancellationToken _) { calls++; return Task.FromResult<Sample?>(new Sample("db")); }

        await cache.GetOrCreateAsync("k", Factory);
        await cache.GetOrCreateAsync("k", Factory);

        calls.Should().Be(2);
    }

    [Fact]
    public async Task A_broken_cache_never_breaks_the_request()
    {
        var broken = Substitute.For<IDistributedCache>();
        broken.GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<byte[]?>(new InvalidOperationException("redis down")));
        broken.SetAsync(Arg.Any<string>(), Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("redis down")));

        var cache = new CacheService(broken, Options.Create(new CacheSettings()), NullLogger<CacheService>.Instance);

        var value = await cache.GetOrCreateAsync<Sample>("k", _ => Task.FromResult<Sample?>(new Sample("db")));

        value.Should().Be(new Sample("db"));
    }
}
