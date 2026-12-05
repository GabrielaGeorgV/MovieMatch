using MovieMatch.Application.Common;

namespace MovieMatch.Application.Recommendations;

public interface IRecommendationService
{
    Task<Result<RecommendationPageViewModel>> GetAsync(
        RecommendationQuery query,
        CancellationToken cancellationToken = default);
}
