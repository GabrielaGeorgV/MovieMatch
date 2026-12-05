namespace MovieMatch.Application.Interfaces;

public interface ICurrentUser
{
    Task<string?> GetUserIdAsync(CancellationToken cancellationToken = default);
}
