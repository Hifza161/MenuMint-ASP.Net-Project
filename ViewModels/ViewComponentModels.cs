namespace MenuMint.ViewModels;

public record RestaurantBadgeVm(string Name, string Slug, string? LogoPath);

public record LargestMenuEntry(string Name, int Items, int Percent);

public class LargestMenusVm
{
    public List<LargestMenuEntry> Entries { get; set; } = new();
}