namespace MovieMatch.Application.Interfaces;

public interface IAccountService
{
    Task<bool> ChangeAdminRoleAsync(
        string targetUserId,
        bool grant,
        CancellationToken cancellationToken = default);
}