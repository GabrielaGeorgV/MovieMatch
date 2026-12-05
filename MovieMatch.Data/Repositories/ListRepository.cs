using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class ListRepository(ApplicationDbContext context) : IListRepository
{
    public async Task<IReadOnlyList<ListItemData>> GetItemsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await context.WatchlistItems
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .Select(item => new ListItemData(
                new MovieCardData(
                    item.MovieId,
                    item.Movie.Title,
                    item.Movie.ReleaseYear,
                    item.Movie.DurationMinutes,
                    item.Movie.MovieGenres
                        .OrderBy(link => link.Genre.Name)
                        .ThenBy(link => link.GenreId)
                        .Select(link => link.Genre.Name)
                        .ToArray(),
                    item.Movie.PosterUrl,
                    context.Ratings
                        .Where(rating => rating.MovieId == item.MovieId)
                        .Average(rating => (double?)rating.Value)),
                item.ListType,
                item.AddedAtUtc,
                item.WatchedAt,
                context.Ratings
                    .Where(rating => rating.MovieId == item.MovieId && rating.UserId == userId)
                    .Select(rating => (int?)rating.Value)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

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

    public void Remove(WatchlistItem item) => context.WatchlistItems.Remove(item);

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
