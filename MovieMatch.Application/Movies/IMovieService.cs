using MovieMatch.Application.Common;

namespace MovieMatch.Application.Movies;

public interface IMovieService
{
    Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(
        MovieSearchQuery query,
        CancellationToken cancellationToken = default);

    Task<Result<MovieDetailsViewModel>> GetMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default);
}
