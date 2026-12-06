using MovieMatch.Application.Common;

namespace MovieMatch.Application.Preferences;

public interface IPreferenceService
{
    Task<Result<IReadOnlyList<int>>> GetMyGenresAsync(CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<int>>> SetGenresAsync(
        IReadOnlyList<int> genreIds,
        CancellationToken cancellationToken = default);
}
