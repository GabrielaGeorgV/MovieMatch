
using Microsoft.AspNetCore.Identity;

namespace MovieMatch.Web.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        await SeedRolesAsync(roleManager);

        var adminEmail = configuration["AdminAccount:Email"];

        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            return;
        }

        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser is null)
        {
            throw new InvalidOperationException(
                $"Admin account '{adminEmail}' was not found. Register the account first.");
        }

        if (!adminUser.EmailConfirmed)
        {
            throw new InvalidOperationException(
                "The configured admin account email is not confirmed.");
        }

        if (!await userManager.IsInRoleAsync(adminUser, RoleNames.Admin))
        {
            var result = await userManager.AddToRoleAsync(
                adminUser,
                RoleNames.Admin);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    result.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Could not assign Admin role: {errors}");
            }
        }
    }

    private static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles =
        {
            RoleNames.User,
            RoleNames.Admin
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        ", ",
                        result.Errors.Select(error => error.Description));

                    throw new InvalidOperationException(
                        $"Could not create role '{role}': {errors}");
                }
            }
        }
    }
}
