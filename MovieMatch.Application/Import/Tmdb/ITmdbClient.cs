using MovieMatch.Application.Common;

namespace MovieMatch.Application.Import.Tmdb;

public interface ITmdbClient
{
    Task<Result<IReadOnlyList<ExternalMovieSummary>>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default);

    Task<Result<ExternalMovieData>> GetMovieAsync(
        int tmdbId,
        CancellationToken cancellationToken = default);
}