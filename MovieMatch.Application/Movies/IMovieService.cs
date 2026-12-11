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

    Task<Result<int>> CreateMovieAsync(
        MovieWriteModel model,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> UpdateMovieAsync(
        int movieId,
        MovieWriteModel model,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default);

    Task<Result<MovieAdminEditViewModel>> GetMovieForAdminAsync(
        int movieId,
        CancellationToken cancellationToken = default);
}
