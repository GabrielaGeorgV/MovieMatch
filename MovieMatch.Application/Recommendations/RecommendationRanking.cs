namespace MovieMatch.Application.Recommendations;

public sealed record RecommendationRanking(
    RecommendationState State,
    IReadOnlyList<RankedRecommendation> Items);
