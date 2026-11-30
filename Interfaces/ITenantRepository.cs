namespace MenuMint.Interfaces;

/// <summary>
/// Generic reads for entities owned by one restaurant (Category, MenuItem).
/// Every method needs the restaurant id, so one owner can never reach another owner's rows.
/// </summary>
public interface ITenantRepository<T> where T : class
{
    Task<List<T>> GetAllAsync(int restaurantId);
    Task<T?> GetByIdAsync(int id, int restaurantId);
    Task<bool> ExistsAsync(int id, int restaurantId);
    Task<int> CountAsync(int restaurantId);
}