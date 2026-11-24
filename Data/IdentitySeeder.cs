using MenuMint.Models;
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

        // Credentials come from configuration (appsettings.json, appsettings.Production.json or environment variables)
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
        }
    }
}