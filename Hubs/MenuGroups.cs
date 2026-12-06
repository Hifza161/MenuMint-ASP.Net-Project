namespace MenuMint.Hubs;

// Group names in one place, so the hub and the notifier can never disagree
public static class MenuGroups
{
    public static string Menu(string slug) => "menu:" + slug.ToLowerInvariant();   // guests of one public menu
    public static string Owner(int restaurantId) => "owner:" + restaurantId;       // the owner of that restaurant
}