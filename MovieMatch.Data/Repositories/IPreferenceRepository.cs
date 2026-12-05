namespace MovieMatch.Data.Repositories;

public interface IPreferenceRepository
{
    Task<IReadOnlyList<int>> GetGenreIdsAsync(string userId, CancellationToken cancellationToken = default);

    Task StageReplacementAsync(
        string userId,
        IReadOnlyCollection<int> genreIds,
        CancellationToken cancellationToken = default);
}
