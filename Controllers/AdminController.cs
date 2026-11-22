using MenuMint.Interfaces;
using MenuMint.Models;
using MenuMint.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MenuMint.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAdminRepository _admin;
    private readonly IRestaurantRepository _restaurants;
    private readonly ILogger<AdminController> _logger;

    public AdminController(UserManager<ApplicationUser> userManager, IAdminRepository admin,
        IRestaurantRepository restaurants, ILogger<AdminController> logger)
    {
        _userManager = userManager;
        _admin = admin;
        _restaurants = restaurants;
        _logger = logger;
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var name = (await _userManager.GetUserAsync(User))?.FullName;
        ViewData["AdminName"] = string.IsNullOrWhiteSpace(name) ? "Platform Admin" : name;
        await next();
    }

    // ---------- DASHBOARD ----------
    public async Task<IActionResult> Dashboard()
    {
        var stats = await _admin.GetStatsAsync();
        var months = await _admin.GetMonthlySignupsAsync(6);
        var recent = await _admin.GetRecentAsync(5);
        var largest = await _admin.GetLargestAsync(5);
        var inactive = await _admin.GetInactiveAsync();

        return View(new AdminDashboardViewModel
        {
            Total = stats.Total,
            Active = stats.Active,
            Inactive = stats.Inactive,
            TotalItems = stats.TotalItems,
            Months = months.Select(m => new MonthBarVm
            {
                Label = new DateTime(m.Year, m.Month, 1).ToString("MMM"),
                Count = m.Count
            }).ToList(),
            Recent = recent.Select(ToRow).ToList(),
            Largest = largest.Select(ToRow).ToList(),
            Deactivated = inactive.Select(ToRow).ToList()
        });
    }

    // ---------- RESTAURANTS ----------
    public async Task<IActionResult> Restaurants()
    {
        var rows = await _admin.GetRestaurantsAsync();
        return View(rows.Select(ToRow).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var r = await _restaurants.GetByIdAsync(id);
        if (r is null) return NotFound();

        var activate = !r.IsActive;

        // 1) the restaurant (its public menu goes offline or back online)
        await _restaurants.SetActiveAsync(id, activate);

        // 2) the owner's account (blocks the login)
        var owner = await _userManager.FindByIdAsync(r.OwnerUserId);
        if (owner is not null)
        {
            owner.IsActive = activate;
            var result = await _userManager.UpdateAsync(owner);

            if (!result.Succeeded)
            {
                await _restaurants.SetActiveAsync(id, !activate);   // keep both in step
                _logger.LogError("Could not update owner {Owner}: {Errors}", owner.Email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                TempData["Error"] = "⚠️ Could not update the account. Nothing was changed.";
                return RedirectToAction(nameof(Restaurants));
            }

            // Deactivating also signs the owner out of any session that is already open
            if (!activate) await _userManager.UpdateSecurityStampAsync(owner);
        }

        TempData["Success"] = activate
            ? $"✅ \"{r.Name}\" is active again. Its public menu is back online."
            : $"⏸️ \"{r.Name}\" was deactivated. Its menu is offline and the owner is signed out.";

        return RedirectToAction(nameof(Restaurants));
    }

    private static AdminRowVm ToRow(AdminRestaurantRow x) => new()
    {
        Id = x.Restaurant.RestaurantId,
        Name = x.Restaurant.Name,
        Slug = x.Restaurant.Slug,
        OwnerName = x.OwnerName,
        OwnerEmail = x.OwnerEmail,
        Items = x.ItemCount,
        Categories = x.CategoryCount,
        Joined = x.Restaurant.CreatedAt,
        IsActive = x.Restaurant.IsActive
    };
}