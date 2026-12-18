using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data;
using MovieMatch.Web.Data;
using ApplicationUser = MovieMatch.Data.Identity.ApplicationUser;

namespace MovieMatch.Web.Services;

public class AccountService : IAccountService
{
    private const string AdminRequired = "Само администратор може да управлява ролите.";
    private const string LastAdmin = "Това е последният администратор и не може да загуби ролята си.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAccessGuard _accessGuard;
    private readonly ICurrentUser _currentUser;
    private readonly ApplicationDbContext _dbContext;

    public AccountService(
        UserManager<ApplicationUser> userManager,
        IAccessGuard accessGuard,
        ICurrentUser currentUser,
        ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _accessGuard = accessGuard;
        _currentUser = currentUser;
        _dbContext = dbContext;
    }

    public async Task<Result<IReadOnlyList<AccountUserViewModel>>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        if (!await _accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<IReadOnlyList<AccountUserViewModel>>.Forbidden(AdminRequired);
        }

        var myId = await _currentUser.GetUserIdAsync(cancellationToken);

        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);

        var adminIds = (await _userManager.GetUsersInRoleAsync(RoleNames.Admin))
            .Select(user => user.Id)
            .ToHashSet();

        IReadOnlyList<AccountUserViewModel> result = users
            .Select(user => new AccountUserViewModel(
                user.Id,
                user.Email ?? user.UserName ?? "(без имейл)",
                adminIds.Contains(user.Id),
                user.Id == myId))
            .ToList();

        return Result<IReadOnlyList<AccountUserViewModel>>.Success(result);
    }

    public async Task<Result<bool>> ChangeAdminRoleAsync(
        string targetUserId,
        bool grant,
        CancellationToken cancellationToken = default)
    {
        if (!await _accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<bool>.Forbidden(AdminRequired);
        }

        var targetUser = await _userManager.FindByIdAsync(targetUserId);

        if (targetUser is null)
        {
            return Result<bool>.NotFound("Потребителят не е намерен.");
        }

        var isAdmin = await _userManager.IsInRoleAsync(
            targetUser,
            RoleNames.Admin);

        if (grant == isAdmin)
        {
            return Result<bool>.Success(true); // вече е в желаното състояние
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
                    return Result<bool>.Conflict(LastAdmin);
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
                return Result<bool>.Conflict(grant
                    ? "Ролята не можа да се даде. Опитайте отново."
                    : "Ролята не можа да се отнеме. Опитайте отново.");
            }

            await transaction.CommitAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
