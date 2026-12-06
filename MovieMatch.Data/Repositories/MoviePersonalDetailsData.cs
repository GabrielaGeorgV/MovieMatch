using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public sealed record MoviePersonalDetailsData(
    int? Rating,
    ListType? ListType,
    DateOnly? WatchedAt,
    int? ReviewId);
