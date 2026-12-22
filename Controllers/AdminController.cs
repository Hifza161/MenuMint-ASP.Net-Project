using System.Diagnostics;
using Dapper;
using MenuMint.Authorization;
using MenuMint.Data;
using MenuMint.Extensions;
using MenuMint.Interfaces;
using MenuMint.Models;
using MenuMint.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Distributed;

namespace MenuMint.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const string FilterKey = "admin.restaurants.filter";   // session key

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAdminRepository _admin;
    private readonly IRestaurantRepository _restaurants;
    private readonly ILogger<AdminController> _logger;
    private readonly IMenuNotifier _notifier;
    private readonly ICategoryRepository _categories;
    private readonly IMenuItemRepository _items;
    private readonly IImageStorageService _images;

    public AdminController(UserManager<ApplicationUser> userManager, IAdminRepository admin,
        IRestaurantRepository restaurants, ICategoryRepository categories, IMenuItemRepository items,
        IImageStorageService images, IMenuNotifier notifier, ILogger<AdminController> logger)
    {
        _userManager = userManager;
        _categories = categories;
        _items = items;
        _images = images;
        _admin = admin;
        _restaurants = restaurants;
        _notifier = notifier;
        _logger = logger;
    }

    private bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var name = User.FindFirst(AppClaims.FullName)?.Value;   // a claim, so no database query
        ViewData["AdminName"] = string.IsNullOrWhiteSpace(name) ? "Platform Admin" : name;
        await next();
    }

    // ---------- DASHBOARD ----------
    // The "Largest menus" card is a view component (LargestMenusViewComponent), so it is not loaded here.
    public async Task<IActionResult> Dashboard()
    {
        var stats = await _admin.GetStatsAsync();
        var months = await _admin.GetMonthlySignupsAsync(6);
        var recent = await _admin.GetRecentAsync(5);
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
            Deactivated = inactive.Select(ToRow).ToList()
        });
    }

    // ---------- SYSTEM STATUS ----------
    // Services are injected into the action, because only this page needs them
    public async Task<IActionResult> SystemStatus([FromServices] IDistributedCache cache,
        [FromServices] IDbConnectionFactory database, [FromServices] IWebHostEnvironment env)
    {
        var model = new SystemStatusViewModel
        {
            CacheProvider = cache is MemoryDistributedCache ? "In-memory (no Redis configured)" : "Redis",
            Environment = env.EnvironmentName
        };

        var timer = Stopwatch.StartNew();
        try
        {
            var probe = Guid.NewGuid().ToString("N");
            await cache.SetStringAsync("health:probe", probe,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1) });
            model.CacheOk = await cache.GetStringAsync("health:probe") is not null;
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Cache health check failed."); }
        model.CacheMilliseconds = timer.ElapsedMilliseconds;

        timer.Restart();
        try
        {
            using var db = database.CreateConnection();
            model.DatabaseOk = await db.ExecuteScalarAsync<int>("SELECT 1") == 1;
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Database health check failed."); }
        model.DatabaseMilliseconds = timer.ElapsedMilliseconds;

        return View(model);
    }

    // ---------- RESTAURANTS ----------
    public async Task<IActionResult> Restaurants()
    {
        // SESSION: restore the search text and status filter from the admin's last visit
        var state = HttpContext.Session.GetObject<AdminListState>(FilterKey) ?? new AdminListState();
        var search = NormalizeSearch(state.Search);
        var status = NormalizeStatus(state.Status);

        var rows = await _admin.SearchRestaurantsAsync(search, ToActive(status));
        var stats = await _admin.GetStatsAsync();

        return View(new AdminRestaurantsViewModel
        {
            Rows = rows.Select(ToRow).ToList(),
            Search = search,
            Status = status,
            Total = stats.Total,
            Active = stats.Active,
            Inactive = stats.Inactive
        });
    }

    // AJAX: the table rows for the current search text and status filter (partial view)
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> RestaurantRows(string? q, string? status) => RowsAsync(q, status, null);

    // ---------- ONE RESTAURANT ----------
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var r = await _restaurants.GetByIdAsync(id);
        if (r is null) return NotFound();

        var owner = await _userManager.FindByIdAsync(r.OwnerUserId);
        return View(new AdminRestaurantDetailsViewModel
        {
            Restaurant = r,
            OwnerName = owner?.FullName ?? "(account missing)",
            OwnerEmail = owner?.Email ?? "",
            Categories = await _categories.GetSummariesAsync(id),
            Items = await _items.GetByRestaurantAsync(id)
        });
    }

    // Permanent. The admin has to type the restaurant's name to confirm.
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.DeleteRestaurants)]
    public async Task<IActionResult> Delete(int id, string? confirmName)
    {
        var r = await _restaurants.GetByIdAsync(id);
        if (r is null) return NotFound();

        if (!string.Equals(confirmName?.Trim(), r.Name, StringComparison.Ordinal))
        {
            TempData["Error"] = "⚠️ The name did not match. Nothing was deleted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Remember the image files before the rows disappear
        var images = (await _items.GetByRestaurantAsync(id)).Select(i => i.ImagePath)
            .Append(r.LogoPath).Append(r.CoverPath).ToList();

        await _restaurants.DeleteWithMenuAsync(id);

        var owner = await _userManager.FindByIdAsync(r.OwnerUserId);
        if (owner is not null)
        {
            var result = await _userManager.DeleteAsync(owner);
            if (!result.Succeeded)
                _logger.LogError("Restaurant {Id} was deleted but its owner {Owner} was not.", id, owner.Email);
        }

        foreach (var path in images) _images.Delete(path);
        await _notifier.MenuChangedAsync(r.Slug, "deleted");   // also removes the cached menu

        _logger.LogInformation("Admin {Admin} deleted restaurant {Id}.", User.Identity?.Name, id);
        TempData["Success"] = $"🗑️ \"{r.Name}\" and its owner account were deleted.";
        return RedirectToAction(nameof(Restaurants));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.ManageRestaurants)]
    public async Task<IActionResult> Toggle(int id, string? q, string? status, bool fromDetails = false)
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

        await _notifier.MenuChangedAsync(r.Slug, activate ? "activated" : "deactivated");   // open guest pages react at once

        var message = activate
            ? $"✅ \"{r.Name}\" is active again. Its public menu is back online."
            : $"⏸️ \"{r.Name}\" was deactivated. Its menu is offline and the owner is signed out.";

        if (fromDetails)
        {
            TempData["Success"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
        return await RowsAsync(q, status, message);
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

        var search = NormalizeSearch(q);
        var statusValue = NormalizeStatus(status);

        // SESSION: remember the filter, so it is still there when the admin comes back to this page
        HttpContext.Session.SetObject(FilterKey, new AdminListState { Search = search, Status = statusValue });

        var rows = await _admin.SearchRestaurantsAsync(search, ToActive(statusValue));
        var stats = await _admin.GetStatsAsync();

        Response.Headers["X-Counts"] = $"{stats.Total},{stats.Active},{stats.Inactive}";
        if (message is not null)
        {
            Response.Headers["X-Toast"] = Uri.EscapeDataString(message);
            if (error) Response.Headers["X-Toast-Error"] = "1";
        }

        return PartialView("_RestaurantRows", rows.Select(ToRow).ToList());
    }

    private static string NormalizeSearch(string? q)
    {
        q = (q ?? "").Trim();
        return q.Length > 100 ? q[..100] : q;
    }

    private static string NormalizeStatus(string? status) => status is "1" or "0" ? status : "all";

    private static bool? ToActive(string status) => status switch { "1" => true, "0" => false, _ => null };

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