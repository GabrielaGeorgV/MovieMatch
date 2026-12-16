using MovieMatch.Application.Common;

namespace MovieMatch.Application.Movies;

public interface IAdminMovieEditService
{
    Task<Result<MovieAdminEditViewModel>> GetMovieForAdminAsync(
        int movieId,
        CancellationToken cancellationToken = default);

    Task<Result<int>> CreateMovieAsync(
        MovieEditRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> UpdateMovieAsync(
        int movieId,
        MovieEditRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteMovieAsync(int movieId, CancellationToken cancellationToken = default);
}
