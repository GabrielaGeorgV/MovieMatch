namespace MovieMatch.Domain.Entities;

public class MovieLanguage
{
    public int MovieId { get; set; }

    public Movie Movie { get; set; } = null!;

    public int LanguageId { get; set; }

    public Language Language { get; set; } = null!;
}
