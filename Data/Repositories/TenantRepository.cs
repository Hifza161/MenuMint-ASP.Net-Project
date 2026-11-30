using Dapper;
using MenuMint.Interfaces;

namespace MenuMint.Data.Repositories;

public abstract class TenantRepository<T> : ITenantRepository<T> where T : class
{
    protected readonly IDbConnectionFactory Factory;

    protected TenantRepository(IDbConnectionFactory factory) => Factory = factory;

    protected abstract string TableName { get; }
    protected abstract string KeyColumn { get; }
    protected virtual string OrderBy => KeyColumn;

    private const string TenantColumn = "RestaurantId";   // every tenant table has this column

    public virtual async Task<List<T>> GetAllAsync(int restaurantId)
    {
        using var db = Factory.CreateConnection();
        return (await db.QueryAsync<T>(
            $"SELECT * FROM {TableName} WHERE {TenantColumn} = @restaurantId ORDER BY {OrderBy}",
            new { restaurantId })).ToList();
    }

    public virtual async Task<T?> GetByIdAsync(int id, int restaurantId)
    {
        using var db = Factory.CreateConnection();
        return await db.QuerySingleOrDefaultAsync<T>(
            $"SELECT * FROM {TableName} WHERE {KeyColumn} = @id AND {TenantColumn} = @restaurantId",
            new { id, restaurantId });
    }

    public virtual async Task<bool> ExistsAsync(int id, int restaurantId)
    {
        using var db = Factory.CreateConnection();
        return await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(1) FROM {TableName} WHERE {KeyColumn} = @id AND {TenantColumn} = @restaurantId",
            new { id, restaurantId }) > 0;
    }

    public virtual async Task<int> CountAsync(int restaurantId)
    {
        using var db = Factory.CreateConnection();
        return await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM {TableName} WHERE {TenantColumn} = @restaurantId",
            new { restaurantId });
    }
}