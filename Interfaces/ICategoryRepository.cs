using MenuMint.Models;

namespace MenuMint.Interfaces;

public interface ICategoryRepository : ITenantRepository<Category>
{
    // Inherited: GetAllAsync(rid), GetByIdAsync(id, rid), ExistsAsync(id, rid), CountAsync(rid)

    /// <summary>All categories with their item counts, in display order.</summary>
    Task<List<CategorySummary>> GetSummariesAsync(int restaurantId);

    Task<bool> NameExistsAsync(int restaurantId, string name, int? excludeCategoryId = null);

    /// <summary>Adds the category at the end of the list and returns its id.</summary>
    Task<int> CreateAsync(int restaurantId, string name);

    Task<bool> RenameAsync(int categoryId, int restaurantId, string name);
    Task<bool> SetActiveAsync(int categoryId, int restaurantId, bool isActive);

    /// <summary>Swaps the category with its neighbour, inside a transaction.</summary>
    Task<bool> MoveAsync(int categoryId, int restaurantId, bool up);

    Task<DeleteCategoryResult> DeleteAsync(int categoryId, int restaurantId);
}