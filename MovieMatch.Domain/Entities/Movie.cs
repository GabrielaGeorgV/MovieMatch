namespace MovieMatch.Domain.Entities;

public class Movie
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? ImdbId { get; set; }

    public int? TmdbId { get; set; }

    public int ReleaseYear { get; set; }

    public int DurationMinutes { get; set; }

    public string? Description { get; set; }

    public string? PosterUrl { get; set; }

    public ICollection<MovieGenre> MovieGenres { get; set; }
        = new List<MovieGenre>();

    public ICollection<MovieLanguage> MovieLanguages { get; set; }
        = new List<MovieLanguage>();
}
