using System.Security.Claims;
using MenuMint.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace MenuMint.Tests;

public class AuthorizationTests
{
    private static ClaimsPrincipal User(string role, string status, params string[] permissions)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, role), new(AppClaims.AccountStatus, status) };
        claims.AddRange(permissions.Select(p => new Claim(AppClaims.Permission, p)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private static async Task<bool> Allowed(ClaimsPrincipal user, string policy)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMenuMintAuthorization();
        await using var provider = services.BuildServiceProvider();

        var auth = provider.GetRequiredService<IAuthorizationService>();
        return (await auth.AuthorizeAsync(user, null, policy)).Succeeded;
    }

    [Fact]
    public async Task AdminNeedsTheMatchingPermissionClaim()
    {
        var staff = User("Admin", "active", Permissions.ManageRestaurants);

        Assert.True(await Allowed(staff, Policies.ManageRestaurants));
        Assert.False(await Allowed(staff, Policies.DeleteRestaurants));
        Assert.False(await Allowed(staff, Policies.ManageUsers));
    }

    [Fact]
    public async Task PermissionClaimWithoutTheAdminRoleIsNotEnough() =>
        Assert.False(await Allowed(User("Owner", "active", Permissions.ManageUsers), Policies.ManageUsers));

    [Fact]
    public async Task DeactivatedAdminIsRefused() =>
        Assert.False(await Allowed(User("Admin", "inactive", Permissions.ManageUsers), Policies.ManageUsers));

    [Fact]
    public void StaffCannotGrantWhatTheyDoNotHave()
    {
        var granted = AdminAccessRules.Grantable(
            new[] { Permissions.DeleteRestaurants, Permissions.ManageUsers, "made.up" },
            new[] { Permissions.ManageUsers });

        Assert.Contains(Permissions.ManageUsers, granted);
        Assert.DoesNotContain(Permissions.DeleteRestaurants, granted);
        Assert.DoesNotContain("made.up", granted);
    }

    [Theory]
    [InlineData("me", false, "users.manage", false)]           // yourself
    [InlineData("other", true, "users.manage", false)]         // the main admin
    [InlineData("other", false, "restaurants.delete", false)]  // someone with more access
    [InlineData("other", false, "users.manage", true)]
    public void CanModifyRules(string targetId, bool isMain, string targetPermission, bool expected) =>
        Assert.Equal(expected, AdminAccessRules.CanModify(
            "me", new[] { Permissions.ManageUsers }, targetId, new[] { targetPermission }, isMain));
}