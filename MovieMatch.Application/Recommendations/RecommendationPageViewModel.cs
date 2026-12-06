namespace MovieMatch.Application.Recommendations;

public sealed record RecommendationPageViewModel(
    RecommendationState State,
    IReadOnlyList<RecommendationViewModel> Items);
