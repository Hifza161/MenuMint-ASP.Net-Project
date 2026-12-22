using MenuMint.Caching;
using MenuMint.Interfaces;
using MenuMint.Models;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MenuMint.Tests;

public class CachedPublicMenuRepositoryTests
{
    private sealed class CountingRepository : IPublicMenuRepository
    {
        public int Calls;
        public PublicMenu? Menu = new() { Restaurant = new Restaurant { Name = "Saffron", Slug = "saffron" } };

        public Task<PublicMenu?> GetBySlugAsync(string slug)
        {
            Calls++;
            return Task.FromResult(Menu);
        }
    }

    // Behaves like a Redis server that is down
    private sealed class BrokenCache : IDistributedCache
    {
        public byte[]? Get(string key) => throw new TimeoutException();
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => throw new TimeoutException();
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw new TimeoutException();
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => throw new TimeoutException();
        public void Refresh(string key) => throw new TimeoutException();
        public Task RefreshAsync(string key, CancellationToken token = default) => throw new TimeoutException();
        public void Remove(string key) => throw new TimeoutException();
        public Task RemoveAsync(string key, CancellationToken token = default) => throw new TimeoutException();
    }

    private readonly CountingRepository _inner = new();

    private CachedPublicMenuRepository Create(IDistributedCache? cache = null) => new(
        _inner,
        cache ?? new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
        NullLogger<CachedPublicMenuRepository>.Instance,
        TimeSpan.FromMinutes(5));

    [Fact]
    public async Task SecondRequest_IsServedFromTheCache()
    {
        var repo = Create();

        await repo.GetBySlugAsync("saffron");
        var second = await repo.GetBySlugAsync("SAFFRON");

        Assert.Equal(1, _inner.Calls);
        Assert.NotNull(second);
        Assert.Equal("Saffron", second.Restaurant.Name);
    }

    [Fact]
    public async Task RemoveAsync_ForcesAFreshRead()
    {
        var repo = Create();

        await repo.GetBySlugAsync("saffron");
        await repo.RemoveAsync("saffron");
        await repo.GetBySlugAsync("saffron");

        Assert.Equal(2, _inner.Calls);
    }

    [Fact]
    public async Task UnknownSlug_IsNotCached()
    {
        _inner.Menu = null;
        var repo = Create();

        await repo.GetBySlugAsync("nope");
        await repo.GetBySlugAsync("nope");

        Assert.Equal(2, _inner.Calls);
    }

    [Fact]
    public async Task BrokenCache_StillServesTheMenu()
    {
        var repo = Create(new BrokenCache());

        var menu = await repo.GetBySlugAsync("saffron");
        await repo.RemoveAsync("saffron");

        Assert.NotNull(menu);
    }
}