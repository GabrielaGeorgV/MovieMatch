using Microsoft.AspNetCore.Identity;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data.Identity;

namespace MovieMatch.Web.Services;

internal sealed class CurrentUserDisplayNameService(
    ICurrentUser currentUser,
    UserManager<ApplicationUser> userManager)
{
    public async Task<string> GetAsync(CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(userId))
            return "Потребител";

        var user = await userManager.FindByIdAsync(userId);

        return string.IsNullOrWhiteSpace(user?.DisplayName)
            ? "Потребител"
            : user.DisplayName.Trim();
    }
}
