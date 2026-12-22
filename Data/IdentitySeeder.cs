using MenuMint.Models;
using System.Security.Claims;
using MenuMint.Authorization;
using Microsoft.AspNetCore.Identity;

namespace MenuMint.Data;

public static class IdentitySeeder
{
    public static readonly string[] Roles = { "Admin", "Owner" };

    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        foreach (var role in Roles)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        // Credentials come from configuration (appsettings.json or Azure app settings)
        var adminEmail = config["Admin:Email"] ?? "admin@menumint.com";
        var adminPassword = config["Admin:Password"] ?? "Admin12345";

        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Platform Admin",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
            else
                logger.LogWarning("The admin account was not created: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            // The main admin always holds every permission. This also upgrades the admin
            // of an already deployed database, which has no permission claims yet.
            var main = await userManager.FindByEmailAsync(adminEmail);
            if (main is not null && await userManager.IsInRoleAsync(main, AppRoles.Admin))
            {
                var held = (await userManager.GetClaimsAsync(main))
                    .Where(c => c.Type == AppClaims.Permission)
                    .Select(c => c.Value)
                    .ToHashSet();

                var missing = Permissions.All.Where(p => !held.Contains(p))
                    .Select(p => new Claim(AppClaims.Permission, p))
                    .ToList();

                if (missing.Count > 0) await userManager.AddClaimsAsync(main, missing);
            }
        }
    }
}