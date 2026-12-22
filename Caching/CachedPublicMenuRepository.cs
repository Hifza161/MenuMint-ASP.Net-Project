using System.Text.Json;
using MenuMint.Interfaces;
using MenuMint.Models;
using Microsoft.Extensions.Caching.Distributed;

namespace MenuMint.Caching;

// DECORATOR + CACHE-ASIDE: same interface as the real repository, with the cache in front of it.
//   1. look in the cache (Redis on Azure, memory on a developer PC)
//   2. on a miss, read the database and put the result in the cache
//   3. when the menu changes, the entry is removed (see MenuNotifier)
// A broken cache must never break the public menu, so every cache call is inside try/catch.
public class CachedPublicMenuRepository : IPublicMenuRepository, IPublicMenuCache
{
    private readonly IPublicMenuRepository _inner;
    private readonly IDistributedCache _cache;
    private readonly ILogger<CachedPublicMenuRepository> _logger;
    private readonly TimeSpan _lifetime;

    public CachedPublicMenuRepository(IPublicMenuRepository inner, IDistributedCache cache,
        ILogger<CachedPublicMenuRepository> logger, TimeSpan lifetime)
    {
        _inner = inner;
        _cache = cache;
        _logger = logger;
        _lifetime = lifetime;
    }

    // Slugs are not case sensitive in the database, so the key is not either
    public static string Key(string slug) => "public-menu:" + slug.ToLowerInvariant();

    public async Task<PublicMenu?> GetBySlugAsync(string slug)
    {
        var key = Key(slug);

        try
        {
            var json = await _cache.GetStringAsync(key);
            if (json is not null)
            {
                _logger.LogInformation("Cache HIT {Key}", key);
                return JsonSerializer.Deserialize<PublicMenu>(json);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache read failed for {Key}. Using the database.", key);
        }

        _logger.LogInformation("Cache MISS {Key}", key);
        var menu = await _inner.GetBySlugAsync(slug);
        if (menu is null) return null;   // unknown slugs are not cached

        try
        {
            // The lifetime is a safety net: even a missed invalidation heals by itself
            await _cache.SetStringAsync(key, JsonSerializer.Serialize(menu),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = _lifetime });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache write failed for {Key}.", key);
        }

        return menu;
    }

    public async Task RemoveAsync(string slug)
    {
        try
        {
            await _cache.RemoveAsync(Key(slug));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache remove failed for {Slug}.", slug);
        }
    }
}