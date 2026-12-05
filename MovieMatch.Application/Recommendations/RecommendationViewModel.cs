using MovieMatch.Application.Movies;

namespace MovieMatch.Application.Recommendations;

public sealed record RecommendationViewModel(
    MovieCardViewModel MovieCard,
    double Score,
    string Explanation);
