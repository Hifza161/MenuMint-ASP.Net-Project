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

    private bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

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

    // AJAX: the table rows for the current search text and status filter (partial view)
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> RestaurantRows(string? q, string? status) => RowsAsync(q, status, null);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, string? q, string? status)
    {
        var r = await _restaurants.GetByIdAsync(id);
        if (r is null)
            return await RowsAsync(q, status, "⚠️ That restaurant no longer exists.", error: true);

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
                return await RowsAsync(q, status, "⚠️ Could not update the account. Nothing was changed.", error: true);
            }

            if (!activate) await _userManager.UpdateSecurityStampAsync(owner);   // signs the owner out of open sessions
        }

        return await RowsAsync(q, status, activate
            ? $"✅ \"{r.Name}\" is active again. Its public menu is back online."
            : $"⏸️ \"{r.Name}\" was deactivated. Its menu is offline and the owner is signed out.");
    }

    // Normal request: toast through TempData + redirect (works without JavaScript).
    // AJAX request:   the filtered rows as a PARTIAL VIEW; the chip counts and the toast text travel in headers.
    private async Task<IActionResult> RowsAsync(string? q, string? status, string? message, bool error = false)
    {
        if (!IsAjax)
        {
            if (message is not null) TempData[error ? "Error" : "Success"] = message;
            return RedirectToAction(nameof(Restaurants));
        }

        q = q?.Trim();
        if (q is { Length: > 100 }) q = q[..100];
        bool? active = status switch { "1" => true, "0" => false, _ => null };

        var rows = await _admin.SearchRestaurantsAsync(q, active);
        var stats = await _admin.GetStatsAsync();

        Response.Headers["X-Counts"] = $"{stats.Total},{stats.Active},{stats.Inactive}";
        if (message is not null)
        {
            Response.Headers["X-Toast"] = Uri.EscapeDataString(message);
            if (error) Response.Headers["X-Toast-Error"] = "1";
        }

        return PartialView("_RestaurantRows", rows.Select(ToRow).ToList());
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