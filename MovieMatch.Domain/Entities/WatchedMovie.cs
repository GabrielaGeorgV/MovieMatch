namespace MovieMatch.Domain.Entities;

public class WatchedMovie
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int MovieId { get; set; }

    public Movie Movie { get; set; } = null!;

    public DateTimeOffset AddedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateOnly? WatchedOn { get; set; }
}
