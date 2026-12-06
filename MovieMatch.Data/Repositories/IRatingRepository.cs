using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public interface IRatingRepository
{
    Task<Rating?> FindAsync(string userId, int movieId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RatedMovieGenresData>> GetHighRatingsAsync(
        string userId,
        CancellationToken cancellationToken = default);

    void Add(Rating rating);

    void Remove(Rating rating);

    void SetValue(Rating rating, int value, DateTime updatedAtUtc);

    Task<MovieRatingSummaryData> GetSummaryAsync(int movieId, CancellationToken cancellationToken = default);
}
