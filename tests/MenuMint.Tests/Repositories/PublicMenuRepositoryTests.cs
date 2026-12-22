using MenuMint.Data.Repositories;
using MenuMint.Models;
using MenuMint.Tests.Fakes;

namespace MenuMint.Tests.Repositories;

public class PublicMenuRepositoryTests
{
    private readonly FakeDatabase _db = new();
    private PublicMenuRepository Repo => new(_db);

    [Fact]
    public async Task GetBySlugAsync_ReturnsNullForAnUnknownSlug()
    {
        _db.Rows(Table.Of<Restaurant>(), Table.Of<Category>(), Table.Of<MenuItem>());

        Assert.Null(await Repo.GetBySlugAsync("nope"));
    }

    [Fact]
    public async Task GetBySlugAsync_GroupsItemsAndSkipsEmptyCategories()
    {
        _db.Rows(
            Table.Of(new Restaurant { RestaurantId = 3, Name = "Saffron", Slug = "saffron" }),
            Table.Of(
                new Category { CategoryId = 1, RestaurantId = 3, Name = "Starters" },
                new Category { CategoryId = 2, RestaurantId = 3, Name = "Empty" }),
            Table.Of(new MenuItem { MenuItemId = 9, RestaurantId = 3, CategoryId = 1, Name = "Bruschetta" }));

        var menu = await Repo.GetBySlugAsync("saffron");

        Assert.NotNull(menu);
        var section = Assert.Single(menu.Sections);
        Assert.Equal("Starters", section.Category.Name);
        Assert.Equal("Bruschetta", Assert.Single(section.Items).Name);
        Assert.Single(_db.Commands);   // one round trip
    }
}