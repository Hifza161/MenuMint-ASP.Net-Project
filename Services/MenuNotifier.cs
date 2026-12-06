using MenuMint.Hubs;
using MenuMint.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace MenuMint.Services;

public class MenuNotifier : IMenuNotifier
{
    private readonly IHubContext<MenuHub> _hub;
    private readonly ILogger<MenuNotifier> _logger;

    public MenuNotifier(IHubContext<MenuHub> hub, ILogger<MenuNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task MenuChangedAsync(string slug, string reason)
    {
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