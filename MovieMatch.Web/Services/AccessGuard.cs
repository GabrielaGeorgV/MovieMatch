using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Application.Interfaces;
using MovieMatch.Web.Data;
using ApplicationUser = MovieMatch.Data.Identity.ApplicationUser;

namespace MovieMatch.Web.Services;

public class AccessGuard : IAccessGuard
{
	private readonly AuthenticationStateProvider _authenticationStateProvider;
	private readonly UserManager<ApplicationUser> _userManager;

	public AccessGuard(
		AuthenticationStateProvider authenticationStateProvider,
		UserManager<ApplicationUser> userManager)
	{
		_authenticationStateProvider = authenticationStateProvider;
		_userManager = userManager;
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

		return await _userManager.IsInRoleAsync(user, RoleNames.Admin);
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

		return await _userManager.Users
			.FirstOrDefaultAsync(
				user => user.Id == userId,
				cancellationToken);
	}
}