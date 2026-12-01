using MenuMint.Interfaces;
using MenuMint.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MenuMint.ViewComponents;

// The "Largest menus" ranking on the admin dashboard, with its own query.
public class LargestMenusViewComponent : ViewComponent
{
    private readonly IAdminRepository _admin;

    public LargestMenusViewComponent(IAdminRepository admin) => _admin = admin;

    // Invoked as:  Component.InvokeAsync("LargestMenus", new { take = 5 })
    public async Task<IViewComponentResult> InvokeAsync(int take = 5)
    {
        var rows = await _admin.GetLargestAsync(Math.Clamp(take, 1, 20));
        var max = Math.Max(1, rows.Count == 0 ? 1 : rows.Max(r => r.ItemCount));

        return View(new LargestMenusVm
        {
            Entries = rows.Select(r => new LargestMenuEntry(
                r.Restaurant.Name, r.ItemCount, r.ItemCount * 100 / max)).ToList()
        });
    }
}