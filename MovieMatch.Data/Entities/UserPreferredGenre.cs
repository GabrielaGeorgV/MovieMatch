using MovieMatch.Data.Identity;

namespace MovieMatch.Data.Entities;

public class UserPreferredGenre
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int GenreId { get; set; }
    public Genre Genre { get; set; } = null!;
}
