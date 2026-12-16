using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public interface IReviewRepository
{
    Task<Review?> FindAsync(string userId, int movieId, CancellationToken cancellationToken = default);

    Task<string?> GetAuthorDisplayNameAsync(string userId, CancellationToken cancellationToken = default);

    void Add(Review review);

    void Remove(Review review);
}
