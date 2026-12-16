using MovieMatch.Application.Common;

namespace MovieMatch.Application.Interfaces;

public interface IAccountService
{
    /// <summary>
    /// Всички потребители и дали всеки е администратор (FR-03). Само за администратор.
    /// </summary>
    Task<Result<IReadOnlyList<AccountUserViewModel>>> GetUsersAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Дава (grant = true) или отнема ролята Admin. Последният администратор не може да я загуби.
    /// </summary>
    Task<Result<bool>> ChangeAdminRoleAsync(
        string targetUserId,
        bool grant,
        CancellationToken cancellationToken = default);
}

/// <summary>Потребител в страницата „Роли“. IsMe = това е текущият администратор.</summary>
public sealed record AccountUserViewModel(string Id, string Email, bool IsAdmin, bool IsMe);
