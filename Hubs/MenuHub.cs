using System.Security.Claims;
using MenuMint.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MenuMint.Hubs;

public class MenuHub : Hub
{
    private readonly IRestaurantRepository _restaurants;
    private readonly IViewerTracker _viewers;

    public MenuHub(IRestaurantRepository restaurants, IViewerTracker viewers)
    {
        _restaurants = restaurants;
        _viewers = viewers;
    }

    // Guests (no login): join the group of the menu they are looking at
    public async Task JoinMenu(string slug)
    {
        slug = (slug ?? string.Empty).Trim();
        if (slug.Length == 0 || slug.Length > 120) return;

        var restaurant = await _restaurants.GetBySlugAsync(slug);
        if (restaurant is null) return;

        await Groups.AddToGroupAsync(Context.ConnectionId, MenuGroups.Menu(restaurant.Slug));

        var count = _viewers.Join(Context.ConnectionId, restaurant.RestaurantId);
        await Clients.Group(MenuGroups.Owner(restaurant.RestaurantId)).SendAsync("viewers", count);
    }

    // Owners only: join the private group that receives the live viewer count
    [Authorize(Roles = "Owner")]
    public async Task JoinOwner()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return;

        var restaurant = await _restaurants.GetByOwnerIdAsync(userId);   // the group comes from the logged-in user, never from the client
        if (restaurant is null) return;

        await Groups.AddToGroupAsync(Context.ConnectionId, MenuGroups.Owner(restaurant.RestaurantId));
        await Clients.Caller.SendAsync("viewers", _viewers.Count(restaurant.RestaurantId));
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_viewers.Leave(Context.ConnectionId) is int restaurantId)
            await Clients.Group(MenuGroups.Owner(restaurantId))
                         .SendAsync("viewers", _viewers.Count(restaurantId));

        await base.OnDisconnectedAsync(exception);
    }
}