using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public interface IListRepository
{
    Task<WatchlistItem?> FindAsync(string userId, int movieId, CancellationToken cancellationToken = default);

    void Add(WatchlistItem item);

    void MarkWatched(WatchlistItem item);

    void SetState(WatchlistItem item, ListType type, DateOnly? watchedAt);
}
