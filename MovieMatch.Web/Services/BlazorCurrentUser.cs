using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using MovieMatch.Application.Interfaces;

namespace MovieMatch.Web.Services;

internal sealed class BlazorCurrentUser(AuthenticationStateProvider authenticationStateProvider)
    : ICurrentUser
{
    public async Task<string?> GetUserIdAsync(CancellationToken cancellationToken = default)
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync()
            .WaitAsync(cancellationToken);

        return state.User.Identity?.IsAuthenticated == true
            ? state.User.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
    }
}
