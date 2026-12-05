namespace MovieMatch.Data.Repositories;

public sealed record MovieRecommendationData(
    int Id,
    string Title,
    int ReleaseYear,
    int DurationMinutes,
    IReadOnlyList<CatalogLookupItem> Genres,
    string? PosterUrl,
    double? AverageRating);
