namespace MovieMatch.Application.Interfaces;

public interface IAccessGuard
{
	Task<bool> RequireUserAsync(
		CancellationToken cancellationToken = default);

	Task<bool> RequireAdminAsync(
		CancellationToken cancellationToken = default);

	Task<bool> MustChangePasswordAsync(
		CancellationToken cancellationToken = default);
}