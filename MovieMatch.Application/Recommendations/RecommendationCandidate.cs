using MovieMatch.Application.Movies;

namespace MovieMatch.Application.Recommendations;

public sealed record RecommendationCandidate(int MovieId, IReadOnlyList<MovieLookupViewModel> Genres);
