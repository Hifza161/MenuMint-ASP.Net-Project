using Dapper;
using MenuMint.Data;
using MenuMint.Interfaces;
using MenuMint.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace MenuMint.Controllers;

// TEMPORARY: self-test for the generic repositories. Delete after it passes.
public class DiagnosticsGenericController : Controller
{
    private readonly IRestaurantRepository _restaurants;
    private readonly ICategoryRepository _categories;
    private readonly IMenuItemRepository _items;
    private readonly IDbConnectionFactory _factory;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IWebHostEnvironment _env;

    public DiagnosticsGenericController(IRestaurantRepository restaurants, ICategoryRepository categories,
        IMenuItemRepository items, IDbConnectionFactory factory,
        UserManager<ApplicationUser> users, IWebHostEnvironment env)
    {
        _restaurants = restaurants; _categories = categories; _items = items;
        _factory = factory; _users = users; _env = env;
    }

    [HttpGet("/diag/generic")]
    public async Task<IActionResult> Run()
    {
        if (!_env.IsDevelopment()) return NotFound();

        var admin = await _users.FindByEmailAsync("admin@menumint.com");
        if (admin is null) return Content("Admin user not found. Start the app once so the seeder creates it.");

        var log = new List<string>();
        void Check(string name, bool ok) => log.Add($"{(ok ? "PASS" : "FAIL")}  {name}");

        await CleanupAsync(admin.Id);
        try
        {
            // ---------- IRepository<T>: Restaurant ----------
            var rid = await _restaurants.AddAsync(new Restaurant
            {
                OwnerUserId = admin.Id,
                Name = "Diag Generic",
                Slug = "diag-generic",
                Description = "",
                Address = "",
                Phone = ""
            });
            Check("AddAsync returns the new id", rid > 0);

            var found = await _restaurants.GetByIdAsync(rid);
            Check("GetByIdAsync finds it", found?.Name == "Diag Generic" && found.Slug == "diag-generic");
            Check("GetByIdAsync returns null for a missing id", await _restaurants.GetByIdAsync(rid + 9999) is null);
            Check("ExistsAsync is true for it and false for a missing id",
                await _restaurants.ExistsAsync(rid) && !await _restaurants.ExistsAsync(rid + 9999));
            Check("CountAsync counts at least this restaurant", await _restaurants.CountAsync() >= 1);
            Check("GetAllAsync includes it", (await _restaurants.GetAllAsync()).Any(r => r.RestaurantId == rid));

            var e = (await _restaurants.GetByIdAsync(rid))!;
            e.Name = "Diag Renamed"; e.Description = "changed"; e.IsActive = false;
            e.Slug = "hacked-slug"; e.OwnerUserId = "someone-else";          // must NOT be saved
            Check("UpdateAsync returns true", await _restaurants.UpdateAsync(e));

            var u = (await _restaurants.GetByIdAsync(rid))!;
            Check("UpdateAsync saves the editable columns", u.Name == "Diag Renamed" && u.Description == "changed" && !u.IsActive);
            Check("PROTECTED: UpdateAsync cannot change the slug", u.Slug == "diag-generic");
            Check("PROTECTED: UpdateAsync cannot change the owner", u.OwnerUserId == admin.Id);

            var ghost = (await _restaurants.GetByIdAsync(rid))!;
            ghost.RestaurantId = rid + 9999;
            Check("UpdateAsync returns false for a missing id", !await _restaurants.UpdateAsync(ghost));

            // ---------- ITenantRepository<T>: Category ----------
            var other = rid + 9999;
            var cBurgers = await _categories.CreateAsync(rid, "Burgers");
            var cApps = await _categories.CreateAsync(rid, "Appetizers");

            var cats = await _categories.GetAllAsync(rid);
            Check("GetAllAsync(rid) returns this restaurant's categories in display order",
                string.Join(",", cats.Select(c => c.Name)) == "Burgers,Appetizers");
            Check("GetByIdAsync(id, rid) finds a category", (await _categories.GetByIdAsync(cBurgers, rid))?.Name == "Burgers");
            Check("SCOPE: GetByIdAsync with another restaurant returns nothing", await _categories.GetByIdAsync(cBurgers, other) is null);
            Check("ExistsAsync(id, rid) respects the restaurant",
                await _categories.ExistsAsync(cBurgers, rid) && !await _categories.ExistsAsync(cBurgers, other));
            Check("CountAsync(rid) counts only this restaurant", await _categories.CountAsync(rid) == 2 && await _categories.CountAsync(other) == 0);
            Check("SCOPE: GetAllAsync with another restaurant is empty", (await _categories.GetAllAsync(other)).Count == 0);

            // ---------- ITenantRepository<T>: MenuItem ----------
            MenuItem Dish(int cat, string name) => new()
            {
                RestaurantId = rid,
                CategoryId = cat,
                Name = name,
                Description = "",
                Price = 100,
                Emoji = "",
                IsAvailable = true
            };
            var iZinger = await _items.CreateAsync(Dish(cBurgers, "Zinger"));
            var iPie = await _items.CreateAsync(Dish(cApps, "Apple Pie"));

            Check("MenuItem GetAllAsync(rid) is ordered by name",
                string.Join(",", (await _items.GetAllAsync(rid)).Select(i => i.Name)) == "Apple Pie,Zinger");
            Check("MenuItem GetByIdAsync(id, rid) finds an item", (await _items.GetByIdAsync(iZinger, rid))?.Name == "Zinger");
            Check("SCOPE: MenuItem GetByIdAsync with another restaurant returns nothing", await _items.GetByIdAsync(iZinger, other) is null);
            Check("MenuItem CountAsync(rid) and ExistsAsync work",
                await _items.CountAsync(rid) == 2 && await _items.ExistsAsync(iPie, rid) && !await _items.ExistsAsync(iPie, other));

            // ---------- Entity-specific rules still apply on top of the generic base ----------
            Check("Category with items cannot be deleted",
                await _categories.DeleteAsync(cBurgers, rid) == DeleteCategoryResult.HasItems);

            // ---------- IRepository<T>.DeleteAsync ----------
            var refused = await TryAsync(() => _restaurants.DeleteAsync(rid));
            Check("DeleteAsync is refused while the menu still has items (foreign key)", refused is SqlException);

            await _items.DeleteAsync(iZinger, rid);
            await _items.DeleteAsync(iPie, rid);
            Check("DeleteAsync removes the restaurant once its items are gone", await _restaurants.DeleteAsync(rid));
            Check("The restaurant is gone", await _restaurants.GetByIdAsync(rid) is null);
            Check("Its categories were removed by the cascade", await _categories.CountAsync(rid) == 0);
            Check("DeleteAsync returns false for a missing id", !await _restaurants.DeleteAsync(rid));
        }
        catch (Exception ex)
        {
            log.Add($"FAIL  Unexpected exception: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            await CleanupAsync(admin.Id);
        }

        var failed = log.Count(l => l.StartsWith("FAIL"));
        var summary = failed == 0 ? $"ALL {log.Count} CHECKS PASSED" : $"{failed} OF {log.Count} CHECKS FAILED";
        return Content(summary + "\n\n" + string.Join("\n", log) + "\n\n(Test data was removed.)", "text/plain");
    }

    private static async Task<Exception?> TryAsync(Func<Task> action)
    {
        try { await action(); return null; }
        catch (Exception ex) { return ex; }
    }

    private async Task CleanupAsync(string ownerUserId)
    {
        using var db = _factory.CreateConnection();
        await db.ExecuteAsync(@"
            DELETE i FROM dbo.MenuItems i JOIN dbo.Restaurants r ON r.RestaurantId = i.RestaurantId WHERE r.OwnerUserId = @ownerUserId;
            DELETE FROM dbo.Restaurants WHERE OwnerUserId = @ownerUserId;", new { ownerUserId });
    }
}