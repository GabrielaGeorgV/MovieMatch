namespace MovieMatch.Data.Repositories;

public sealed record MovieDataPage(IReadOnlyList<MovieCardData> Items, int TotalCount);
