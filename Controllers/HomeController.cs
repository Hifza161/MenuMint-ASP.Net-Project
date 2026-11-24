using MenuMint.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MenuMint.Controllers;

public class HomeController : Controller
{
    private readonly IAdminRepository _admin;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IAdminRepository admin, ILogger<HomeController> logger)
    {
        _admin = admin;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        // The landing page links to a real, active menu (the biggest one), if there is one.
        // If the lookup fails, the page still loads, just without those links.
        try
        {
            var largest = await _admin.GetLargestAsync(10);
            ViewData["DemoSlug"] = largest
                .FirstOrDefault(r => r.Restaurant.IsActive && r.ItemCount > 0)?
                .Restaurant.Slug;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load a demo menu for the landing page.");
        }

        return View();
    }

    // Shown for 404 / 403 / etc. (wired up in Program.cs)
    public IActionResult Status(int code = 404) => View("StatusPage", code);

    // Shown for unhandled exceptions outside Development
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View("StatusPage", 500);
}