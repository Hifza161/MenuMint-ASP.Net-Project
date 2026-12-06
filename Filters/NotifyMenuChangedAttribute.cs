using MenuMint.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MenuMint.Filters;

// Put it on a controller. After any POST that saved something, the guests of that restaurant's menu are told to refresh.
public class NotifyMenuChangedAttribute : TypeFilterAttribute
{
    public NotifyMenuChangedAttribute() : base(typeof(NotifyMenuChangedFilter)) { }
}

public class NotifyMenuChangedFilter : IAsyncActionFilter
{
    private readonly ICurrentRestaurantService _current;
    private readonly IMenuNotifier _notifier;

    public NotifyMenuChangedFilter(ICurrentRestaurantService current, IMenuNotifier notifier)
    {
        _current = current;
        _notifier = notifier;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();   // the action has finished and its database changes are saved

        if (!HttpMethods.IsPost(context.HttpContext.Request.Method)) return;   // only posts change anything
        if (executed.Exception is not null) return;
        if (executed.Result is ViewResult or NotFoundResult or NotFoundObjectResult) return;   // form re-shown or missing: nothing was saved

        var restaurant = await _current.GetAsync();
        if (restaurant is null) return;

        var action = context.RouteData.Values["action"]?.ToString() ?? "change";
        await _notifier.MenuChangedAsync(restaurant.Slug, action);
    }
}