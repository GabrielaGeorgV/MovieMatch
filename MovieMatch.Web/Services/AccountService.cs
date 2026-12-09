
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data;
using MovieMatch.Web.Data;
using ApplicationUser = MovieMatch.Data.Identity.ApplicationUser;

namespace MovieMatch.Web.Services;

public class AccountService : IAccountService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAccessGuard _accessGuard;
    private readonly ApplicationDbContext _dbContext;

    public AccountService(
        UserManager<ApplicationUser> userManager,
        IAccessGuard accessGuard,
        ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _accessGuard = accessGuard;
        _dbContext = dbContext;
    }

    public async Task<bool> ChangeAdminRoleAsync(
        string targetUserId,
        bool grant,
        CancellationToken cancellationToken = default)
    {
        if (!await _accessGuard.RequireAdminAsync(cancellationToken))
        {
            return false;
        }

        var targetUser = await _userManager.FindByIdAsync(targetUserId);

        if (targetUser is null)
        {
            return false;
        }

        var isAdmin = await _userManager.IsInRoleAsync(
            targetUser,
            RoleNames.Admin);

        if (grant && isAdmin)
        {
            return true;
        }

        if (!grant && !isAdmin)
        {
            return true;
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            if (!grant)
            {
                var adminRole = await _dbContext.Roles
                    .SingleAsync(
                        role => role.Name == RoleNames.Admin,
                        cancellationToken);

                var adminCount = await _dbContext.UserRoles
                    .CountAsync(
                        userRole => userRole.RoleId == adminRole.Id,
                        cancellationToken);

                if (adminCount <= 1)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return false;
                }
            }

            var result = grant
                ? await _userManager.AddToRoleAsync(
                    targetUser,
                    RoleNames.Admin)
                : await _userManager.RemoveFromRoleAsync(
                    targetUser,
                    RoleNames.Admin);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
