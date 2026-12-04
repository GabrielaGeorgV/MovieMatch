using MovieMatch.Data.Identity;

namespace MovieMatch.Data.Entities;

public class WatchlistItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int MovieId { get; set; }
    public Movie Movie { get; set; } = null!;

    public ListType ListType { get; set; } = ListType.WantToWatch;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public DateOnly? WatchedAt { get; set; }
}
