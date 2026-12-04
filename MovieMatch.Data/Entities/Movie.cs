namespace MovieMatch.Data.Entities;

public class Movie
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int ReleaseYear { get; set; }
    public int Duration { get; set; }
    public string? Description { get; set; }
    public string? PosterUrl { get; set; }
    public string? IMDbId { get; set; }

    public ICollection<MovieGenre> MovieGenres { get; set; }
        = new List<MovieGenre>();

    public ICollection<MovieLanguage> MovieLanguages { get; set; }
        = new List<MovieLanguage>();

    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<WatchlistItem> WatchlistItems { get; set; }
        = new List<WatchlistItem>();
}
