namespace MovieMatch.Application.Recommendations;

public sealed record RecommendationRating(int Value, IReadOnlyList<int> GenreIds);
