namespace MovieMatch.Data.Repositories;

public sealed record RecommendationFilter(
    int? LanguageId,
    int? YearFrom,
    int? YearTo,
    int? MaxDuration);
