namespace MovieMatch.Application.Movies;

public sealed record MovieDetailsViewModel(
    int Id,
    string Title,
    int ReleaseYear,
    int DurationMinutes,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<MovieLookupViewModel> Genres,
    IReadOnlyList<MovieLookupViewModel> Languages,
    double? AverageRating,
    int RatingCount,
    IReadOnlyList<MovieReviewViewModel> Reviews);
