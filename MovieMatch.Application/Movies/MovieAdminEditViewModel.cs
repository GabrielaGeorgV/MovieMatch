namespace MovieMatch.Application.Movies;

public sealed record MovieAdminEditViewModel(
	int Id,
	string Title,
	string? ImdbId,
	int? TmdbId,
	int ReleaseYear,
	int DurationMinutes,
	string? Description,
	string? PosterUrl,
	IReadOnlyList<int> GenreIds,
	IReadOnlyList<int> LanguageIds);