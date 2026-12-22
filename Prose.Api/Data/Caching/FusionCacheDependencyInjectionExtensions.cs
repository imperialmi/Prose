using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Data.Caching;

internal static class FusionCacheDependencyInjectionExtensions
{
    public static IServiceCollection AddFusionCache(this IServiceCollection services)
    {
        FusionCacheServiceCollectionExtensions
            .AddFusionCache(services)
            .WithDefaultEntryOptions(new FusionCacheEntryOptions
            {
                Duration = TimeSpan.FromMinutes(15),
                JitterMaxDuration = TimeSpan.FromSeconds(30),
            });

        return services;
    }
}
