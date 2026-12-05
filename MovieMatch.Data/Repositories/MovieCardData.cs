namespace MovieMatch.Data.Repositories;

public sealed record MovieCardData(
    int Id,
    string Title,
    int ReleaseYear,
    int DurationMinutes,
    IReadOnlyList<string> Genres,
    string? PosterUrl,
    double? AverageRating);
