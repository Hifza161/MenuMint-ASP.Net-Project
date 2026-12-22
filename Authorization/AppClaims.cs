namespace MenuMint.Authorization;

// Claim types added by this application
public static class AppClaims
{
    public const string FullName = "full_name";
    public const string AccountStatus = "account_status";   // "active" or "inactive"
    public const string Permission = "permission";          // one claim per permission of an admin

    public const string Active = "active";
    public const string Inactive = "inactive";
}

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Owner = "Owner";
}

// Values of the "permission" claim (stored in AspNetUserClaims)
public static class Permissions
{
    public const string ManageRestaurants = "restaurants.manage";
    public const string DeleteRestaurants = "restaurants.delete";
    public const string ManageUsers = "users.manage";

    public static readonly IReadOnlyList<(string Value, string Label)> Catalog = new[]
    {
        (ManageRestaurants, "Activate and deactivate restaurants"),
        (DeleteRestaurants, "Delete restaurants permanently"),
        (ManageUsers, "Manage accounts and admin staff")
    };

    public static readonly IReadOnlyList<string> All = Catalog.Select(p => p.Value).ToArray();
}

// Policies are only for what a role alone cannot decide: WHICH admin may do something.
// "Is this an owner / an admin?" stays [Authorize(Roles = "...")].
public static class Policies
{
    public const string ManageRestaurants = "ManageRestaurants";
    public const string DeleteRestaurants = "DeleteRestaurants";
    public const string ManageUsers = "ManageUsers";
}