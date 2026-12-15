namespace MovieMatch.Application.Movies;

public sealed record MovieEditRequest(
    string? Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<int> LanguageIds);
