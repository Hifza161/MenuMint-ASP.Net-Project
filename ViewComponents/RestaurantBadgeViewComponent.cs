using MenuMint.Interfaces;
using MenuMint.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MenuMint.ViewComponents;

// The restaurant card at the top of the owner sidebar. It fetches its own data through dependency injection,
// so the layout and the controllers do not have to pass it around.
public class RestaurantBadgeViewComponent : ViewComponent
{
    private readonly ICurrentRestaurantService _current;

    public RestaurantBadgeViewComponent(ICurrentRestaurantService current) => _current = current;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var restaurant = await _current.GetAsync();     // cached per request, so no extra database query
        if (restaurant is null) return Content(string.Empty);

        return View(new RestaurantBadgeVm(restaurant.Name, restaurant.Slug, restaurant.LogoPath));
    }
}