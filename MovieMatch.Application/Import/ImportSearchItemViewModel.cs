namespace MovieMatch.Application.Import;

public sealed record ImportSearchItemViewModel(
    int TmdbId,
    string Title,
    int? ReleaseYear,
    string? PosterUrl,
    int? ExistingMovieId);