namespace MovieMatch.Domain.Entities;

public class UserPreferredGenre
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int GenreId { get; set; }

    public Genre Genre { get; set; } = null!;
}
