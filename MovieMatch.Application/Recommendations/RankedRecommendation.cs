namespace MovieMatch.Application.Recommendations;

public sealed record RankedRecommendation(int MovieId, double Score, string Explanation);
