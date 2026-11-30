namespace MenuMint.Interfaces;

/// <summary>Generic CRUD for entities that do not belong to one restaurant (for example Restaurant).</summary>
public interface IRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<int> CountAsync();

    /// <summary>Inserts the entity and returns its new id.</summary>
    Task<int> AddAsync(T entity);

    /// <summary>Updates the entity's editable columns. False if it does not exist.</summary>
    Task<bool> UpdateAsync(T entity);

    Task<bool> DeleteAsync(int id);
}