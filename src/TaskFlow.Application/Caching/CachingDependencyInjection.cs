using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskFlow.Application.Settings;

namespace TaskFlow.Application.Caching;

/// <summary>
/// Cache configuration lives in its own file. It registers the settings and the Cache-Aside helper,
/// and falls back to an in-memory IDistributedCache. The Redis provider is registered by the
/// Infrastructure layer (when a Redis connection string exists) and replaces the in-memory one.
/// </summary>
public static class CachingDependencyInjection
{
    public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CacheSettings>(configuration.GetSection(CacheSettings.SectionName));

        // Default implementation; Infrastructure overrides it with Redis when configured.
        services.TryAddSingleton<Microsoft.Extensions.Caching.Distributed.IDistributedCache,
            Microsoft.Extensions.Caching.Distributed.MemoryDistributedCache>();
        services.AddMemoryCache();

        services.AddSingleton<ICacheService, CacheService>();
        return services;
    }
}
