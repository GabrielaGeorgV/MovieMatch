namespace MovieMatch.Application.Movies;

public sealed record MovieCardViewModel(
    int Id,
    string Title,
    int ReleaseYear,
    int Duration,
    IReadOnlyList<string> Genres,
    string? PosterUrl,
    double? AverageRating);
