using MovieMatch.Application.Common;
using MovieMatch.Application.Movies;

namespace MovieMatch.Application.Reviews;

public interface IReviewService
{
    Task<Result<MovieReviewViewModel>> SaveAsync(
        int movieId,
        string? content,
        CancellationToken cancellationToken = default);
}
