using System;
using System.Collections.Generic;
using System.Text;

namespace MovieMatch.Domain.Entities;

public class WatchlistItem
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int MovieId { get; set; }

    public Movie Movie { get; set; } = null!;

    public ListType ListType { get; set; }

    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;

    public DateOnly? WatchedAt { get; set; }
}
