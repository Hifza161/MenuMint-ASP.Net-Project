using Microsoft.AspNetCore.Authorization;

namespace MenuMint.Authorization;

public static class AuthorizationSetup
{
    public static IServiceCollection AddMenuMintAuthorization(this IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationHandler, ActiveAccountHandler>();

        services.AddAuthorization(options =>
        {
            // Each of these = an active admin AND the matching permission claim
            void Permission(string policy, string permission) => options.AddPolicy(policy, p => p
                .RequireRole(AppRoles.Admin)
                .AddRequirements(new ActiveAccountRequirement())
                .RequireClaim(AppClaims.Permission, permission));

            Permission(Policies.ManageRestaurants, Permissions.ManageRestaurants);
            Permission(Policies.DeleteRestaurants, Permissions.DeleteRestaurants);
            Permission(Policies.ManageUsers, Permissions.ManageUsers);
        });

        return services;
    }
}