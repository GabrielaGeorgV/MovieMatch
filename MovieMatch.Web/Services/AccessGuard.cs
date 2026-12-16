
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data;
using MovieMatch.Web.Data;
using ApplicationUser = MovieMatch.Data.Identity.ApplicationUser;

namespace MovieMatch.Web.Services;

public class AccessGuard : IAccessGuard
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;

    public AccessGuard(
        AuthenticationStateProvider authenticationStateProvider,
        IDbContextFactory<ApplicationDbContext> contextFactory)
    {
        _authenticationStateProvider = authenticationStateProvider;
        _contextFactory = contextFactory;
    }

    public async Task<bool> RequireUserAsync(
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentUserAsync(cancellationToken);

        return user is not null && !user.MustChangePassword;
    }

    public async Task<bool> RequireAdminAsync(
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentUserAsync(cancellationToken);

        if (user is null || user.MustChangePassword)
        {
            return false;
        }

        await using var dbContext =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        var adminRoleId = await dbContext.Roles
            .Where(role => role.Name == RoleNames.Admin)
            .Select(role => role.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (adminRoleId is null)
        {
            return false;
        }

        return await dbContext.UserRoles.AnyAsync(
            userRole =>
                userRole.UserId == user.Id &&
                userRole.RoleId == adminRoleId,
            cancellationToken);
    }

    public async Task<bool> MustChangePasswordAsync(
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentUserAsync(cancellationToken);

        return user is not null && user.MustChangePassword;
    }

    private async Task<ApplicationUser?> GetCurrentUserAsync(
        CancellationToken cancellationToken)
    {
        var authenticationState =
            await _authenticationStateProvider.GetAuthenticationStateAsync();

        var principal = authenticationState.User;

        if (principal.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        await using var dbContext =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                user => user.Id == userId,
                cancellationToken);
    }
}
