namespace MenuMint.Authorization;

// Rules that stop a staff member from raising their own (or someone else's) access
public static class AdminAccessRules
{
    /// <summary>
    /// May the actor change this account? Never their own, never the main admin,
    /// and never an account holding a permission the actor does not have.
    /// </summary>
    public static bool CanModify(string actorId, IReadOnlyCollection<string> actorPermissions,
        string targetId, IReadOnlyCollection<string> targetPermissions, bool targetIsMainAdmin) =>
        actorId != targetId
        && !targetIsMainAdmin
        && targetPermissions.All(actorPermissions.Contains);

    /// <summary>The permissions that may really be saved: known ones that the actor holds.</summary>
    public static List<string> Grantable(IEnumerable<string>? requested, IReadOnlyCollection<string> actorPermissions) =>
        (requested ?? Enumerable.Empty<string>())
            .Where(p => Permissions.All.Contains(p) && actorPermissions.Contains(p))
            .Distinct()
            .ToList();
}