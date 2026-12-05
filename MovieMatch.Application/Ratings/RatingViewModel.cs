using MovieMatch.Data.Entities;

namespace MovieMatch.Application.Ratings;

public sealed record RatingViewModel(
    int MovieId,
    int MyRating,
    double? AverageRating,
    int RatingCount,
    ListType MyListType);
