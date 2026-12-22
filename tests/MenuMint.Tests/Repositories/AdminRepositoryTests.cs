using System.Data;
using MenuMint.Data.Repositories;
using MenuMint.Models;
using MenuMint.Tests.Fakes;

namespace MenuMint.Tests.Repositories;

public class AdminRepositoryTests
{
    private readonly FakeDatabase _db = new();
    private AdminRepository Repo => new(_db);

    // Same column order as the JOIN: restaurant columns first, then the owner columns
    private static DataTable JoinedRow() => Table.Of(new
    {
        RestaurantId = 1,
        OwnerUserId = "u1",
        Name = "Saffron",
        Slug = "saffron",
        IsActive = true,
        OwnerName = "Hifza",
        OwnerEmail = "owner@menumint.com",
        ItemCount = 9,
        CategoryCount = 4
    });

    [Fact]
    public async Task GetRestaurantsAsync_SplitsTheRowIntoRestaurantAndOwner()
    {
        _db.Rows(JoinedRow());

        var row = Assert.Single(await Repo.GetRestaurantsAsync());

        Assert.Equal("Saffron", row.Restaurant.Name);
        Assert.Equal("Hifza", row.OwnerName);
        Assert.Equal(9, row.ItemCount);
    }

    [Fact]
    public async Task GetRecentAndLargest_PassTheLimit()
    {
        _db.Rows(JoinedRow()).Rows(JoinedRow());

        await Repo.GetRecentAsync(5);
        await Repo.GetLargestAsync(3);

        Assert.Equal(5, _db.Commands[0]["take"]);
        Assert.Equal(3, _db.Commands[1]["take"]);
        Assert.Contains("ORDER BY ItemCount DESC", _db.Commands[1].Sql);
    }

    [Fact]
    public async Task GetInactiveAsync_FiltersOnIsActive()
    {
        _db.Rows(JoinedRow());

        await Repo.GetInactiveAsync();

        Assert.Contains("WHERE r.IsActive = 0", _db.Single.Sql);
    }

    [Theory]
    [InlineData("saffron", "%saffron%")]
    [InlineData("  50% off ", @"%50\% off%")]
    [InlineData("a_b[c", @"%a\_b\[c%")]
    public async Task SearchRestaurantsAsync_EscapesWildcards(string typed, string expected)
    {
        _db.Rows(JoinedRow());

        await Repo.SearchRestaurantsAsync(typed, true);

        Assert.Equal(expected, _db.Single["pattern"]);
        Assert.Equal(true, _db.Single["active"]);
    }

    [Fact]
    public async Task SearchRestaurantsAsync_NeverPutsTheSearchTextInTheSql()
    {
        _db.Rows(JoinedRow());

        await Repo.SearchRestaurantsAsync("'; DROP TABLE x;--", null);

        Assert.DoesNotContain("DROP TABLE", _db.Single.Sql);
        Assert.Null(_db.Single["active"]);
    }

    [Fact]
    public async Task GetStatsAsync_MapsTheTotals()
    {
        _db.Rows(Table.Of(new PlatformStats { Total = 7, Active = 6, Inactive = 1, TotalItems = 40 }));

        var stats = await Repo.GetStatsAsync();

        Assert.Equal(6, stats.Active);
        Assert.Equal(40, stats.TotalItems);
    }

    [Fact]
    public async Task GetMonthlySignupsAsync_FillsEmptyMonths()
    {
        var now = DateTime.UtcNow;
        _db.Rows(Table.Of(new MonthlySignup { Year = now.Year, Month = now.Month, Count = 2 }));

        var months = await Repo.GetMonthlySignupsAsync(6);

        Assert.Equal(6, months.Count);
        Assert.Equal(2, months[5].Count);
        Assert.Equal(2, months.Sum(m => m.Count));
    }
}