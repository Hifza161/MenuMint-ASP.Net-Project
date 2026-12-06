namespace MenuMint.Interfaces;

public interface IMenuNotifier
{
    /// <summary>Tells every guest who has this menu open that it changed, so their page refreshes by itself.</summary>
    Task MenuChangedAsync(string slug, string reason);
}