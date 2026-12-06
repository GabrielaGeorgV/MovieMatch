namespace MovieMatch.Application.Recommendations;

public sealed class RecommendationQuery
{
    public int? LanguageId { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public int? MaxDuration { get; set; }
}
