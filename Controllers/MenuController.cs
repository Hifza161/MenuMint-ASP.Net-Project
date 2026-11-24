using MenuMint.Interfaces;
using MenuMint.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MenuMint.Controllers;

[AllowAnonymous]
public class MenuController : Controller
{
    private readonly IPublicMenuRepository _menus;

    public MenuController(IPublicMenuRepository menus) => _menus = menus;

    [HttpGet("m/{slug}")]
    public async Task<IActionResult> Show(string slug)
    {
        // One database round trip: restaurant + active categories + items (Dapper QueryMultiple)
        var menu = await _menus.GetBySlugAsync(slug);

        if (menu is null)
        {
            Response.StatusCode = 404;
            ViewData["Heading"] = "We couldn't find that menu";
            ViewData["Text"] = "The link may be mistyped, or the restaurant may have changed it.";
            return View("Unavailable");
        }

        var r = menu.Restaurant;
        if (!r.IsActive)
        {
            Response.StatusCode = 404;
            ViewData["Heading"] = "This menu is unavailable";
            ViewData["Text"] = "This restaurant's menu is not available right now.";
            return View("Unavailable");
        }

        return View(new PublicMenuViewModel
        {
            Name = r.Name,
            Description = r.Description,
            Address = r.Address,
            Phone = r.Phone,
            LogoPath = r.LogoPath,
            CoverPath = r.CoverPath,
            Sections = menu.Sections.Select(s => new PublicSectionVm
            {
                CategoryId = s.Category.CategoryId,
                Name = s.Category.Name,
                Items = s.Items.Select(i => new PublicItemVm
                {
                    Name = i.Name,
                    Description = i.Description,
                    Price = i.Price,
                    Emoji = string.IsNullOrWhiteSpace(i.Emoji) ? "🍽️" : i.Emoji,
                    ImagePath = i.ImagePath,
                    IsAvailable = i.IsAvailable
                }).ToList()
            }).ToList()
        });
    }
}