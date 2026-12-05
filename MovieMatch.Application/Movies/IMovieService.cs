using MovieMatch.Application.Common;

namespace MovieMatch.Application.Movies;

public interface IMovieService
{
    Task<Result<MovieDetailsViewModel>> GetMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default);
}
