namespace MenuMint.Caching;

/// <summary>Removes a cached public menu after something on it changed.</summary>
public interface IPublicMenuCache
{
    Task RemoveAsync(string slug);
}