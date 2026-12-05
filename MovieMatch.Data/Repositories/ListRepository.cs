using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class ListRepository(ApplicationDbContext context) : IListRepository
{
    public Task<WatchlistItem?> FindAsync(
        string userId,
        int movieId,
        CancellationToken cancellationToken = default)
    {
        return context.WatchlistItems.AsTracking().SingleOrDefaultAsync(
            item => item.UserId == userId && item.MovieId == movieId,
            cancellationToken);
    }

    public void Add(WatchlistItem item) => context.WatchlistItems.Add(item);

    public void MarkWatched(WatchlistItem item)
    {
        item.ListType = ListType.Watched;
        context.Entry(item).Property(entry => entry.ListType).IsModified = true;
    }

    public void SetState(WatchlistItem item, ListType type, DateOnly? watchedAt)
    {
        item.ListType = type;
        item.WatchedAt = watchedAt;
        var entry = context.Entry(item);
        entry.Property(value => value.ListType).IsModified = true;
        entry.Property(value => value.WatchedAt).IsModified = true;
    }
}
