namespace MovieMatch.Application.Import.Tmdb;

public sealed record ExternalMovieData(
    int TmdbId,
    string? Title,
    int? ReleaseYear,
    int? Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<string> GenreNames,
    IReadOnlyList<string> LanguageCodes);