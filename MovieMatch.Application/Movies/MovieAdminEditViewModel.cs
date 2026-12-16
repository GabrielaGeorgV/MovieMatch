namespace MovieMatch.Application.Movies;

public sealed record MovieAdminEditViewModel(
    int Id,
    string Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    int? TmdbId,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<int> LanguageIds);
