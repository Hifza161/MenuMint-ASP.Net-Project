using System.Reflection;
using Dapper;
using MenuMint.Interfaces;

namespace MenuMint.Data.Repositories;

public abstract class Repository<T> : IRepository<T> where T : class
{
    protected readonly IDbConnectionFactory Factory;

    protected Repository(IDbConnectionFactory factory) => Factory = factory;

    // Supplied by the derived class as constants, never from user input
    protected abstract string TableName { get; }
    protected abstract string KeyColumn { get; }                 // must equal the key property name, e.g. RestaurantId
    protected virtual string OrderBy => KeyColumn;
    protected virtual string[] ReadOnlyOnUpdate => Array.Empty<string>();

    // The entity's simple columns (numbers, text, bool, decimal, dates and their nullable forms)
    private static readonly PropertyInfo[] Columns = typeof(T)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.CanRead && p.CanWrite && IsSimple(p.PropertyType))
        .ToArray();

    private static bool IsSimple(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime);
    }

    public virtual async Task<List<T>> GetAllAsync()
    {
        using var db = Factory.CreateConnection();
        return (await db.QueryAsync<T>($"SELECT * FROM {TableName} ORDER BY {OrderBy}")).ToList();
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        using var db = Factory.CreateConnection();
        return await db.QuerySingleOrDefaultAsync<T>(
            $"SELECT * FROM {TableName} WHERE {KeyColumn} = @id", new { id });
    }

    public virtual async Task<bool> ExistsAsync(int id)
    {
        using var db = Factory.CreateConnection();
        return await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(1) FROM {TableName} WHERE {KeyColumn} = @id", new { id }) > 0;
    }

    public virtual async Task<int> CountAsync()
    {
        using var db = Factory.CreateConnection();
        return await db.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {TableName}");
    }

    public virtual async Task<int> AddAsync(T entity)
    {
        var names = Columns.Where(c => c.Name != KeyColumn).Select(c => c.Name).ToList();
        var columnList = string.Join(", ", names);
        var valueList = string.Join(", ", names.Select(n => "@" + n));

        var sql = $"INSERT INTO {TableName} ({columnList}) OUTPUT INSERTED.{KeyColumn} VALUES ({valueList})";

        using var db = Factory.CreateConnection();
        return await db.ExecuteScalarAsync<int>(sql, entity);   // Dapper fills @Name, @Slug ... from the entity's properties
    }

    public virtual async Task<bool> UpdateAsync(T entity)
    {
        var names = Columns
            .Where(c => c.Name != KeyColumn && !ReadOnlyOnUpdate.Contains(c.Name))
            .Select(c => c.Name)
            .ToList();
        var setList = string.Join(", ", names.Select(n => $"{n} = @{n}"));

        var sql = $"UPDATE {TableName} SET {setList} WHERE {KeyColumn} = @{KeyColumn}";

        using var db = Factory.CreateConnection();
        return await db.ExecuteAsync(sql, entity) > 0;
    }

    public virtual async Task<bool> DeleteAsync(int id)
    {
        using var db = Factory.CreateConnection();
        return await db.ExecuteAsync(
            $"DELETE FROM {TableName} WHERE {KeyColumn} = @id", new { id }) > 0;
    }
}