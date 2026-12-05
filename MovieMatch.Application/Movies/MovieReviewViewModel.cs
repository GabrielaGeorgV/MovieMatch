namespace MovieMatch.Application.Movies;

public sealed record MovieReviewViewModel(
    int Id,
    string AuthorName,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string Content);
