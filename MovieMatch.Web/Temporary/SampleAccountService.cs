// ВРЕМЕННО (FR-03). Страницата „Роли“ (Член 2) очаква GetUsersAsync и Result, а услугата на Член 5
// засега има само ChangeAdminRoleAsync, който връща bool. Докато Член 5 не я смени, тази обвивка
// работи направо с ИСТИНСКИТЕ роли от базата (Identity) през UserManager. Нищо не се пази в паметта.
// Когато Член 5 качи новата си услуга: смени @using в AdminRoles.razor и AdminHome.razor и изтрий този файл.
//
// Важно: човек, на когото току-що е дадена или отнета ролята, трябва да излезе и да влезе отново,
// за да се смени менюто и достъпът му.

using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppUser = MovieMatch.Data.Identity.ApplicationUser;

namespace MovieMatch.Web.Temporary;

internal sealed class SampleAccountService(
    AuthenticationStateProvider authenticationStateProvider,
    UserManager<AppUser> userManager) : IAccountService
{
    private const string AdminRole = "Admin"; // същото като RoleNames.Admin на Член 5

    public async Task<Result<IReadOnlyList<UserViewModel>>> GetUsersAsync(CancellationToken ct = default)
    {
        var me = await CurrentUserAsync();
        if (me is null)
            return Result<IReadOnlyList<UserViewModel>>.Unauthenticated();
        if (!me.IsInRole(AdminRole))
            return Result<IReadOnlyList<UserViewModel>>.Forbidden("Само администратор може да вижда ролите.");

        string? myId = me.FindFirstValue(ClaimTypes.NameIdentifier);

        var users = await userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync(ct);

        var admins = (await userManager.GetUsersInRoleAsync(AdminRole))
            .Select(u => u.Id)
            .ToHashSet();

        IReadOnlyList<UserViewModel> result = users
            .Select(u => new UserViewModel(
                u.Id,
                u.Email ?? u.UserName ?? "(без имейл)",
                admins.Contains(u.Id),
                u.Id == myId))
            .ToList();

        return Result<IReadOnlyList<UserViewModel>>.Success(result);
    }

    public async Task<Result<bool>> ChangeAdminRoleAsync(string targetUserId, bool grant, CancellationToken ct = default)
    {
        var me = await CurrentUserAsync();
        if (me is null)
            return Result<bool>.Unauthenticated();
        if (!me.IsInRole(AdminRole))
            return Result<bool>.Forbidden("Само администратор може да променя ролите.");

        var target = await userManager.FindByIdAsync(targetUserId);
        if (target is null)
            return Result<bool>.NotFound("Потребителят не е намерен.");

        bool isAdmin = await userManager.IsInRoleAsync(target, AdminRole);

        if (grant)
        {
            if (isAdmin)
                return Result<bool>.Success(true); // вече е администратор

            var added = await userManager.AddToRoleAsync(target, AdminRole);
            return added.Succeeded
                ? Result<bool>.Success(true)
                : Result<bool>.Conflict("Ролята не можа да се даде. Опитайте отново.");
        }

        if (!isAdmin)
            return Result<bool>.Success(true); // и без това не е администратор

        // Последният администратор не може да загуби ролята си (FR-03).
        var admins = await userManager.GetUsersInRoleAsync(AdminRole);
        if (admins.Count <= 1)
            return Result<bool>.Conflict("Това е последният администратор и не може да загуби ролята си.");

        var removed = await userManager.RemoveFromRoleAsync(target, AdminRole);
        return removed.Succeeded
            ? Result<bool>.Success(true)
            : Result<bool>.Conflict("Ролята не можа да се отнеме. Опитайте отново.");
    }

    private async Task<ClaimsPrincipal?> CurrentUserAsync()
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated == true ? user : null;
    }
}
