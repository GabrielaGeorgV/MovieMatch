namespace MovieMatch.Data.Repositories;

public sealed record MoviePublicFeedbackData(
    double? AverageRating,
    int RatingCount,
    IReadOnlyList<MovieReviewData> Reviews);
