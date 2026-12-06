// ВРЕМЕННО. Роли „Администратор“ в паметта, докато ролите на Член 5 (клон feature/identity-auth) не влязат в master (FR-03).
// Потребителите се взимат от ИСТИНСКАТА база (Identity) — това са хората, които са се регистрирали.
// Кой е администратор се пази само в паметта. Първият, който отвори страницата с роли, става администратор.

using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MovieMatch.Web.Temporary;

internal sealed class SampleAccountService(
    AuthenticationStateProvider authenticationStateProvider,
    UserManager<MovieMatch.Data.Identity.ApplicationUser> userManager,
    SampleStore store) : IAccountService
{
    public async Task<Result<IReadOnlyList<UserViewModel>>> GetUsersAsync(CancellationToken ct = default)
    {
        string? myId = await CurrentUserIdAsync();
        if (myId is null)
            return Result<IReadOnlyList<UserViewModel>>.Unauthenticated();

        var users = await userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new { u.Id, u.Email, u.UserName })
            .ToListAsync(ct);

        lock (store.Sync)
        {
            // Временно: ако още няма администратор, първият влязъл става такъв.
            if (store.AdminUserIds.Count == 0)
                store.AdminUserIds.Add(myId);

            IReadOnlyList<UserViewModel> result = users
                .Select(u => new UserViewModel(
                    u.Id,
                    u.Email ?? u.UserName ?? "(без имейл)",
                    store.AdminUserIds.Contains(u.Id),
                    u.Id == myId))
                .ToList();

            return Result<IReadOnlyList<UserViewModel>>.Success(result);
        }
    }

    public async Task<Result<bool>> ChangeAdminRoleAsync(string targetUserId, bool grant, CancellationToken ct = default)
    {
        await Task.Delay(150, ct);

        string? myId = await CurrentUserIdAsync();
        if (myId is null)
            return Result<bool>.Unauthenticated();

        if (await userManager.FindByIdAsync(targetUserId) is null)
            return Result<bool>.NotFound("Потребителят не е намерен.");

        lock (store.Sync)
        {
            if (!store.AdminUserIds.Contains(myId))
                return Result<bool>.Forbidden("Само администратор може да променя ролите.");

            if (grant)
            {
                store.AdminUserIds.Add(targetUserId); // повторно даване не прави нищо
                return Result<bool>.Success(true);
            }

            // Последният администратор не може да загуби ролята си (FR-03).
            if (store.AdminUserIds.Count == 1 && store.AdminUserIds.Contains(targetUserId))
                return Result<bool>.Conflict("Това е последният администратор и не може да загуби ролята си.");

            store.AdminUserIds.Remove(targetUserId);
            return Result<bool>.Success(true);
        }
    }

    private async Task<string?> CurrentUserIdAsync()
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated == true
            ? user.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
    }
}
