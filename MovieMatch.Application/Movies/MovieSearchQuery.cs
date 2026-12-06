namespace MovieMatch.Application.Movies;

public sealed class MovieSearchQuery
{
    public const int PageSize = 20;

    public string? Title { get; set; }
    public int? GenreId { get; set; }
    public int? LanguageId { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public int? MaxDuration { get; set; }
    public MovieSort Sort { get; set; } = MovieSort.Title;
    public bool Descending { get; set; }
    public int Page { get; set; } = 1;
}
