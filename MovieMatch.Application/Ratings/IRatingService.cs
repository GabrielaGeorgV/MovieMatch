using MovieMatch.Application.Common;

namespace MovieMatch.Application.Ratings;

public interface IRatingService
{
    Task<Result<RatingViewModel>> SetAsync(
        int movieId,
        int value,
        CancellationToken cancellationToken = default);
}
