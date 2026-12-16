using Microsoft.EntityFrameworkCore;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data;

namespace MovieMatch.Web.Services;

// Публичното име на влезлия потребител за менюто и профила.
// Ползва СОБСТВЕН DbContext от фабриката, а не UserManager: менюто се зарежда едновременно
// със страниците от Account/Manage, които също ползват UserManager, и общият DbContext
// хвърляше „A second operation was started on this context instance…“.
internal sealed class CurrentUserDisplayNameService(
    ICurrentUser currentUser,
    IDbContextFactory<ApplicationDbContext> contextFactory)
{
    public async Task<string> GetAsync(CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(userId))
            return "Потребител";

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var displayName = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => user.DisplayName)
            .FirstOrDefaultAsync(cancellationToken);

        return string.IsNullOrWhiteSpace(displayName)
            ? "Потребител"
            : displayName.Trim();
    }
}
