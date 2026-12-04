namespace MovieMatch.Data.Entities;

public class Genre
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<MovieGenre> MovieGenres { get; set; }
        = new List<MovieGenre>();

    public ICollection<UserPreferredGenre> UserGenrePreferences { get; set; }
        = new List<UserPreferredGenre>();
}
