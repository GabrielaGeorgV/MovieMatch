using MovieMatch.Application.Movies;
using MovieMatch.Data.Entities;

namespace MovieMatch.Application.Lists;

public sealed record ListItemViewModel(
    MovieCardViewModel Movie,
    ListType Type,
    DateTime AddedAt,
    DateOnly? WatchedAt,
    int? MyRating);
