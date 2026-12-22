using MenuMint.Models;

namespace MenuMint.Interfaces;

public interface IRestaurantRepository : IRepository<Restaurant>
{
    // Inherited: GetAllAsync, GetByIdAsync, ExistsAsync, CountAsync, AddAsync, UpdateAsync, DeleteAsync

    Task<Restaurant?> GetByOwnerIdAsync(string ownerUserId);
    Task<Restaurant?> GetBySlugAsync(string slug);
    Task<bool> SlugExistsAsync(string slug);

    /// <summary>Updates name, description, address, phone, logo and cover only.</summary>
    Task<bool> UpdateProfileAsync(Restaurant restaurant);

    Task<bool> SetActiveAsync(int restaurantId, bool isActive);
    Task<bool> MarkQrGeneratedAsync(int restaurantId);

    /// <summary>Deletes the restaurant with its categories and items, all or nothing.</summary>
    Task<bool> DeleteWithMenuAsync(int restaurantId);
}