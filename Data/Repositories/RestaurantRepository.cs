using Dapper;
using MenuMint.Interfaces;
using MenuMint.Models;

namespace MenuMint.Data.Repositories;

public class RestaurantRepository : Repository<Restaurant>, IRestaurantRepository
{
    public RestaurantRepository(IDbConnectionFactory factory) : base(factory) { }

    protected override string TableName => "dbo.Restaurants";
    protected override string KeyColumn => "RestaurantId";
    protected override string OrderBy => "CreatedAt DESC";

    // The generic UpdateAsync can never change these columns
    protected override string[] ReadOnlyOnUpdate => new[] { "OwnerUserId", "Slug", "CreatedAt", "QrGeneratedAt" };

    public async Task<Restaurant?> GetByOwnerIdAsync(string ownerUserId)
    {
        using var db = Factory.CreateConnection();
        return await db.QuerySingleOrDefaultAsync<Restaurant>(
            "SELECT * FROM dbo.Restaurants WHERE OwnerUserId = @ownerUserId", new { ownerUserId });
    }

    public async Task<Restaurant?> GetBySlugAsync(string slug)
    {
        using var db = Factory.CreateConnection();
        return await db.QuerySingleOrDefaultAsync<Restaurant>(
            "SELECT * FROM dbo.Restaurants WHERE Slug = @slug", new { slug });
    }

    public async Task<bool> SlugExistsAsync(string slug)
    {
        using var db = Factory.CreateConnection();
        return await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.Restaurants WHERE Slug = @slug", new { slug }) > 0;
    }

    public async Task<bool> UpdateProfileAsync(Restaurant restaurant)
    {
        const string sql = @"
            UPDATE dbo.Restaurants
            SET Name = @Name, Description = @Description, Address = @Address, Phone = @Phone,
                LogoPath = @LogoPath, CoverPath = @CoverPath
            WHERE RestaurantId = @RestaurantId;";

        using var db = Factory.CreateConnection();
        return await db.ExecuteAsync(sql, restaurant) > 0;
    }

    public async Task<bool> SetActiveAsync(int restaurantId, bool isActive)
    {
        using var db = Factory.CreateConnection();
        return await db.ExecuteAsync(
            "UPDATE dbo.Restaurants SET IsActive = @isActive WHERE RestaurantId = @restaurantId",
            new { restaurantId, isActive }) > 0;
    }

    public async Task<bool> MarkQrGeneratedAsync(int restaurantId)
    {
        // Only the first visit counts, so later visits do not overwrite the date
        using var db = Factory.CreateConnection();
        return await db.ExecuteAsync(
            "UPDATE dbo.Restaurants SET QrGeneratedAt = COALESCE(QrGeneratedAt, SYSUTCDATETIME()) WHERE RestaurantId = @restaurantId",
            new { restaurantId }) > 0;
    }

    public async Task<bool> DeleteWithMenuAsync(int restaurantId)
    {
        using var db = Factory.CreateConnection();
        db.Open();
        using var tx = db.BeginTransaction();

        // Items first: their foreign keys do not cascade. Categories are removed by the cascade.
        await db.ExecuteAsync("DELETE FROM dbo.MenuItems WHERE RestaurantId = @restaurantId",
            new { restaurantId }, tx);
        var deleted = await db.ExecuteAsync("DELETE FROM dbo.Restaurants WHERE RestaurantId = @restaurantId",
            new { restaurantId }, tx);

        tx.Commit();
        return deleted > 0;
    }
}