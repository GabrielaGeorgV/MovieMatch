namespace MovieMatch.Application.Import.Tmdb;

public sealed record ExternalMovieSummary(
    int TmdbId,
    string Title,
    int? ReleaseYear,
    string? PosterUrl);