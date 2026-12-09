using Microsoft.AspNetCore.Identity;
//using ApplicationUser = MovieMatch.Data.Identity.ApplicationUser;

namespace MovieMatch.Web.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        /*UserManager<ApplicationUser> userManager*/
        UserManager<MovieMatch.Data.Identity.ApplicationUser> userManager,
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
            var temporaryPassword =
                configuration["AdminAccount:TemporaryPassword"];

            if (string.IsNullOrWhiteSpace(temporaryPassword))
            {
                throw new InvalidOperationException(
                    "AdminAccount:TemporaryPassword must be configured " +
                    "to create the initial admin account.");
            }

            adminUser = new MovieMatch.Data.Identity.ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                MustChangePassword = true
            };

            var createResult = await userManager.CreateAsync(
                adminUser,
                temporaryPassword);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    createResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Could not create initial admin account: {errors}");
            }
        }

        await EnsureRoleAsync(userManager, adminUser, RoleNames.User);
        await EnsureRoleAsync(userManager, adminUser, RoleNames.Admin);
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

    private static async Task EnsureRoleAsync(
        //UserManager<ApplicationUser> userManager,
        //ApplicationUser user,
        UserManager<MovieMatch.Data.Identity.ApplicationUser> userManager,
        MovieMatch.Data.Identity.ApplicationUser user,
        string role)
    {
        if (await userManager.IsInRoleAsync(user, role))
        {
            return;
        }

        var result = await userManager.AddToRoleAsync(user, role);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                ", ",
                result.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Could not assign role '{role}': {errors}");
        }
    }
}
