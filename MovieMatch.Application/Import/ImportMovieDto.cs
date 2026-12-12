namespace MovieMatch.Application.Import;

public sealed record ImportMovieDto(
    int TmdbId,
    string Title,
    int ReleaseYear,
    int Duration,
    IReadOnlyList<string> GenreNames,
    IReadOnlyList<int> LanguageIds,
    string? Description,
    string? PosterUrl);