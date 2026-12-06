namespace MovieMatch.Application.Movies;

public sealed record MovieReviewViewModel(
    int Id,
    string AuthorName,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string Content)
{
    public bool IsMine { get; init; }

    internal static MovieReviewViewModel FromStoredReview(
        int id,
        string text,
        DateTime createdAtUtc,
        DateTime? updatedAtUtc,
        bool isMine)
    {
        return new MovieReviewViewModel(
            id,
            "Потребител",
            DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
            updatedAtUtc is DateTime updatedAt ? DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc) : null,
            text)
        {
            IsMine = isMine
        };
    }
}
