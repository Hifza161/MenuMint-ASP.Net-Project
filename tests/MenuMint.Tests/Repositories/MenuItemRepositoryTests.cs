using MenuMint.Data.Repositories;
using MenuMint.Models;
using MenuMint.Tests.Fakes;

namespace MenuMint.Tests.Repositories;

public class MenuItemRepositoryTests
{
    private readonly FakeDatabase _db = new();
    private MenuItemRepository Repo => new(_db);

    private static MenuItem Item() =>
        new() { MenuItemId = 5, RestaurantId = 3, CategoryId = 1, Name = "Kulfi", Price = 450 };

    private static MenuItemRow Row() =>
        new() { MenuItemId = 5, RestaurantId = 3, CategoryId = 1, Name = "Kulfi", Price = 450, CategoryName = "Desserts" };

    [Fact]
    public async Task GetByRestaurantAsync_IncludesTheCategoryName()
    {
        _db.Rows(Table.Of(Row()));

        var list = await Repo.GetByRestaurantAsync(3);

        Assert.Equal("Desserts", Assert.Single(list).CategoryName);
        Assert.Equal(3, _db.Single["restaurantId"]);
    }

    [Fact]
    public async Task GetRecentAsync_PassesTheLimit()
    {
        _db.Rows(Table.Of(Row()));

        await Repo.GetRecentAsync(3, 4);

        Assert.Equal(4, _db.Single["take"]);
    }

    [Fact]
    public async Task CreateAsync_ReturnsTheNewId()
    {
        _db.Scalar(40);

        Assert.Equal(40, await Repo.CreateAsync(Item()));
    }

    [Fact]
    public async Task CreateAsync_ReturnsZeroForAForeignCategory()
    {
        _db.Scalar(null);   // WHERE EXISTS matched nothing, so no id came back

        Assert.Equal(0, await Repo.CreateAsync(Item()));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public async Task UpdateAsync_ReportsWhetherARowChanged(int affected, bool expected)
    {
        _db.Affects(affected);

        Assert.Equal(expected, await Repo.UpdateAsync(Item()));
        Assert.Contains("RestaurantId = @RestaurantId", _db.Single.Sql);
    }

    [Fact]
    public async Task ToggleAvailabilityAsync_ReturnsTheNewValue()
    {
        _db.Rows(Table.Of(new ItemToggleResult { IsAvailable = false, Name = "Kulfi" }));

        var result = await Repo.ToggleAvailabilityAsync(5, 3);

        Assert.NotNull(result);
        Assert.False(result.IsAvailable);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsNullForAnotherRestaurantsItem()
    {
        _db.Rows(Table.Of<DeletedItem>());

        Assert.Null(await Repo.DeleteAsync(5, 99));
    }

    [Fact]
    public async Task GetCountsAsync_MapsTheTotals()
    {
        _db.Rows(Table.Of(new ItemCounts { Total = 9, Available = 8, SoldOut = 1 }));

        var counts = await Repo.GetCountsAsync(3);

        Assert.Equal(9, counts.Total);
        Assert.Equal(1, counts.SoldOut);
    }
}