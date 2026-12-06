using MovieMatch.Application.Movies;
using MovieMatch.Data.Entities;

namespace MovieMatch.Application.Recommendations;

public sealed record RecommendationViewModel(
    MovieCardViewModel MovieCard,
    double Score,
    string Explanation)
{
    public ListType? MyListType { get; init; }
}
