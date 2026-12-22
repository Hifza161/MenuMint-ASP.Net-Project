using MenuMint.Caching;
using MenuMint.Hubs;
using MenuMint.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace MenuMint.Services;

public class MenuNotifier : IMenuNotifier
{
    private readonly IHubContext<MenuHub> _hub;
    private readonly IPublicMenuCache _menuCache;
    private readonly ILogger<MenuNotifier> _logger;

    public MenuNotifier(IHubContext<MenuHub> hub, IPublicMenuCache menuCache, ILogger<MenuNotifier> logger)
    {
        _hub = hub;
        _menuCache = menuCache;
        _logger = logger;
    }

    public async Task MenuChangedAsync(string slug, string reason)
    {
        // First drop the cached copy, so the guests who refresh now get the new menu
        await _menuCache.RemoveAsync(slug);

        try
        {
            await _hub.Clients.Group(MenuGroups.Menu(slug)).SendAsync("menuChanged", reason);
        }
        catch (Exception ex)
        {
            // A failed notification must never make the owner's save fail
            _logger.LogWarning(ex, "Could not notify the guests of {Slug}.", slug);
        }
    }
}