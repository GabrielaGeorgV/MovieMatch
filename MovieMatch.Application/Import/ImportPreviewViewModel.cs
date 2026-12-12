namespace MovieMatch.Application.Import;

public sealed record ImportPreviewViewModel(
    int TmdbId,
    string? Title,
    int? ReleaseYear,
    int? Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<string> GenreNames,
    IReadOnlyList<int> SuggestedLanguageIds,
    int? ExistingMovieId);
