namespace MovieMatch.Data.Repositories;

public sealed record MovieReviewData(
    int Id,
    string? AuthorDisplayName,
    string Text,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
