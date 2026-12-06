using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public sealed record ListItemData(
    MovieCardData Movie,
    ListType Type,
    DateTime AddedAtUtc,
    DateOnly? WatchedAt,
    int? MyRating);
