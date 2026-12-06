using MovieMatch.Data.Entities;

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
    IReadOnlyList<MovieReviewViewModel> Reviews)
{
    public int? MyRating { get; init; }
    public ListType? MyListType { get; init; }
    public DateOnly? MyWatchedAt { get; init; }
}
