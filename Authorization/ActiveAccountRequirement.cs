using Microsoft.AspNetCore.Authorization;

namespace MenuMint.Authorization;

// Custom requirement: the signed-in account must not be deactivated
public class ActiveAccountRequirement : IAuthorizationRequirement { }

public class ActiveAccountHandler : AuthorizationHandler<ActiveAccountRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
        ActiveAccountRequirement requirement)
    {
        if (context.User.HasClaim(AppClaims.AccountStatus, AppClaims.Active))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}