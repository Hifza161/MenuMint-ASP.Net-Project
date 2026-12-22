using System.Security.Claims;
using MenuMint.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace MenuMint.Authorization;

// Builds the claims of the signed-in user. The base class adds id, name, roles and the
// claims stored in AspNetUserClaims (our permissions); here two more are added.
// The cookie is re-checked on every request, so changes take effect immediately.
public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public AppUserClaimsPrincipalFactory(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles,
        IOptions<IdentityOptions> options) : base(users, roles, options) { }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AppClaims.FullName, user.FullName ?? string.Empty));
        identity.AddClaim(new Claim(AppClaims.AccountStatus, user.IsActive ? AppClaims.Active : AppClaims.Inactive));
        return identity;
    }
}