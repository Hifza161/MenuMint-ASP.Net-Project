using MenuMint.Models;

namespace MenuMint.Interfaces;

public interface IMenuItemRepository : ITenantRepository<MenuItem>
{
    // Inherited: GetAllAsync(rid), GetByIdAsync(id, rid), ExistsAsync(id, rid), CountAsync(rid)

    /// <summary>All items with their category name, ordered by category then name.</summary>
    Task<List<MenuItemRow>> GetByRestaurantAsync(int restaurantId);

    Task<List<MenuItemRow>> GetRecentAsync(int restaurantId, int take);

    /// <summary>Returns the new id, or 0 if the category does not belong to this restaurant.</summary>
    Task<int> CreateAsync(MenuItem item);

    /// <summary>False if the item or the chosen category does not belong to this restaurant.</summary>
    Task<bool> UpdateAsync(MenuItem item);

    Task<ItemToggleResult?> ToggleAvailabilityAsync(int menuItemId, int restaurantId);
    Task<DeletedItem?> DeleteAsync(int menuItemId, int restaurantId);
    Task<ItemCounts> GetCountsAsync(int restaurantId);
}