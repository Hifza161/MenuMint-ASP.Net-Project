using MenuMint.Data.Repositories;
using MenuMint.Models;
using MenuMint.Tests.Fakes;

namespace MenuMint.Tests.Repositories;

// Also covers the generic TenantRepository<T> base class
public class CategoryRepositoryTests
{
    private readonly FakeDatabase _db = new();
    private CategoryRepository Repo => new(_db);

    private static Category Cat(int id, int order) =>
        new() { CategoryId = id, RestaurantId = 3, Name = "C" + id, DisplayOrder = order };

    [Fact]
    public async Task TenantReads_AlwaysFilterByRestaurant()
    {
        _db.Rows(Table.Of(Cat(1, 1))).Rows(Table.Of(Cat(1, 1))).Scalar(1).Scalar(5);

        await Repo.GetAllAsync(3);
        await Repo.GetByIdAsync(1, 3);
        await Repo.ExistsAsync(1, 3);
        await Repo.CountAsync(3);

        // This is what stops one owner from reading another owner's rows
        Assert.True(_db.Commands.All(c => c.Sql.Contains("RestaurantId = @restaurantId")));
        Assert.True(_db.Commands.All(c => Equals(c["restaurantId"], 3)));
    }

    [Fact]
    public async Task GetSummariesAsync_MapsItemCounts()
    {
        _db.Rows(Table.Of(new CategorySummary { CategoryId = 1, Name = "Starters", IsActive = true, ItemCount = 2 }));

        var list = await Repo.GetSummariesAsync(3);

        Assert.Equal(2, Assert.Single(list).ItemCount);
    }

    [Fact]
    public async Task NameExistsAsync_CanIgnoreTheCategoryBeingRenamed()
    {
        _db.Scalar(0);

        Assert.False(await Repo.NameExistsAsync(3, "Starters", excludeCategoryId: 8));
        Assert.Equal(8, _db.Single["excludeCategoryId"]);
    }

    [Fact]
    public async Task CreateAsync_ReturnsTheNewId()
    {
        _db.Scalar(21);

        Assert.Equal(21, await Repo.CreateAsync(3, "Drinks"));
        Assert.Equal("Drinks", _db.Single["name"]);
    }

    [Fact]
    public async Task RenameAsync_FalseForAnotherRestaurantsCategory()
    {
        _db.Affects(0);

        Assert.False(await Repo.RenameAsync(1, 3, "New"));
    }

    [Fact]
    public async Task SetActiveAsync_SendsTheNewState()
    {
        _db.Affects(1);

        Assert.True(await Repo.SetActiveAsync(1, 3, false));
        Assert.Equal(false, _db.Single["isActive"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MoveAsync_SwapsTheDisplayOrderOfBoth(bool up)
    {
        _db.Rows(Table.Of(Cat(1, 2))).Rows(Table.Of(Cat(2, up ? 1 : 3))).Affects(1).Affects(1);

        Assert.True(await Repo.MoveAsync(1, 3, up));

        Assert.Equal(up ? 1 : 3, _db.Commands[2]["order"]);   // current takes the neighbour's place
        Assert.Equal(2, _db.Commands[3]["order"]);            // neighbour takes the old place
        Assert.True(_db.Committed);
    }

    [Fact]
    public async Task MoveAsync_FalseWhenTheCategoryIsNotFound()
    {
        _db.Rows(Table.Of<Category>());

        Assert.False(await Repo.MoveAsync(1, 3, up: true));
        Assert.False(_db.Committed);
    }

    [Fact]
    public async Task DeleteAsync_Deleted()
    {
        _db.Affects(1);

        Assert.Equal(DeleteCategoryResult.Deleted, await Repo.DeleteAsync(1, 3));
    }

    [Theory]
    [InlineData(1, DeleteCategoryResult.HasItems)]
    [InlineData(0, DeleteCategoryResult.NotFound)]
    public async Task DeleteAsync_ExplainsWhyNothingWasDeleted(int exists, DeleteCategoryResult expected)
    {
        _db.Affects(0).Scalar(exists);

        Assert.Equal(expected, await Repo.DeleteAsync(1, 3));
    }
}