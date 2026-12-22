using MenuMint.Data.Repositories;
using MenuMint.Models;
using MenuMint.Tests.Fakes;

namespace MenuMint.Tests.Repositories;

// Also covers the generic Repository<T> base class
public class RestaurantRepositoryTests
{
    private readonly FakeDatabase _db = new();
    private RestaurantRepository Repo => new(_db);

    private static Restaurant Sample() => new()
    {
        RestaurantId = 7,
        OwnerUserId = "u1",
        Name = "Saffron",
        Slug = "saffron",
        CreatedAt = new DateTime(2026, 1, 5)
    };

    [Fact]
    public async Task GetByIdAsync_MapsTheRow()
    {
        _db.Rows(Table.Of(Sample()));

        var r = await Repo.GetByIdAsync(7);

        Assert.NotNull(r);
        Assert.Equal("Saffron", r.Name);
        Assert.Equal(7, _db.Single["id"]);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenMissing()
    {
        _db.Rows(Table.Of<Restaurant>());

        Assert.Null(await Repo.GetByIdAsync(99));
    }

    [Fact]
    public async Task GetAllAsync_IsNewestFirst()
    {
        _db.Rows(Table.Of(Sample()));

        var all = await Repo.GetAllAsync();

        Assert.Single(all);
        Assert.Contains("ORDER BY CreatedAt DESC", _db.Single.Sql);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public async Task ExistsAsync_UsesTheCount(int count, bool expected)
    {
        _db.Scalar(count);

        Assert.Equal(expected, await Repo.ExistsAsync(7));
    }

    [Fact]
    public async Task CountAsync_ReturnsTheNumber()
    {
        _db.Scalar(4);

        Assert.Equal(4, await Repo.CountAsync());
    }

    [Fact]
    public async Task AddAsync_InsertsAllColumnsExceptTheKey()
    {
        _db.Scalar(12);

        var id = await Repo.AddAsync(Sample());

        Assert.Equal(12, id);
        Assert.False(_db.Single.Parameters.ContainsKey("RestaurantId"));
        Assert.Equal("saffron", _db.Single["Slug"]);
    }

    [Fact]
    public async Task UpdateAsync_NeverChangesReadOnlyColumns()
    {
        _db.Affects(1);

        Assert.True(await Repo.UpdateAsync(Sample()));
        Assert.DoesNotContain("OwnerUserId =", _db.Single.Sql);
        Assert.DoesNotContain("Slug =", _db.Single.Sql);
        Assert.DoesNotContain("CreatedAt =", _db.Single.Sql);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public async Task DeleteAsync_ReportsWhetherARowWasDeleted(int affected, bool expected)
    {
        _db.Affects(affected);

        Assert.Equal(expected, await Repo.DeleteAsync(7));
    }

    [Fact]
    public async Task GetByOwnerIdAsync_FiltersByOwner()
    {
        _db.Rows(Table.Of(Sample()));

        await Repo.GetByOwnerIdAsync("u1");

        Assert.Equal("u1", _db.Single["ownerUserId"]);
    }

    [Fact]
    public async Task GetBySlugAsync_FiltersBySlug()
    {
        _db.Rows(Table.Of(Sample()));

        await Repo.GetBySlugAsync("saffron");

        Assert.Equal("saffron", _db.Single["slug"]);
    }

    [Fact]
    public async Task SlugExistsAsync_TrueWhenTaken()
    {
        _db.Scalar(1);

        Assert.True(await Repo.SlugExistsAsync("saffron"));
    }

    [Fact]
    public async Task UpdateProfileAsync_DoesNotTouchSlugOrStatus()
    {
        _db.Affects(1);

        await Repo.UpdateProfileAsync(Sample());

        Assert.DoesNotContain("Slug", _db.Single.Sql);
        Assert.DoesNotContain("IsActive", _db.Single.Sql);
    }

    [Fact]
    public async Task SetActiveAsync_SendsTheNewState()
    {
        _db.Affects(1);

        await Repo.SetActiveAsync(7, false);

        Assert.Equal(false, _db.Single["isActive"]);
    }

    [Fact]
    public async Task MarkQrGeneratedAsync_KeepsTheFirstDate()
    {
        _db.Affects(1);

        await Repo.MarkQrGeneratedAsync(7);

        Assert.Contains("COALESCE(QrGeneratedAt", _db.Single.Sql);
    }

    [Fact]
    public async Task DeleteWithMenuAsync_DeletesItemsFirstInOneTransaction()
    {
        _db.Affects(3).Affects(1);

        Assert.True(await Repo.DeleteWithMenuAsync(7));

        Assert.Contains("dbo.MenuItems", _db.Commands[0].Sql);
        Assert.Contains("dbo.Restaurants", _db.Commands[1].Sql);
        Assert.True(_db.Commands.All(c => c.InTransaction));
        Assert.True(_db.Committed);
    }
}