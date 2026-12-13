using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class ReviewRepository(ApplicationDbContext context) : IReviewRepository
{
    public Task<Review?> FindAsync(
        string userId,
        int movieId,
        CancellationToken cancellationToken = default)
    {
        return context.Reviews.AsTracking().SingleOrDefaultAsync(
            review => review.UserId == userId && review.MovieId == movieId,
            cancellationToken);
    }

    public Task<string?> GetAuthorDisplayNameAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return context.Users
            .Where(user => user.Id == userId)
            .Select(user => user.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public void Add(Review review) => context.Reviews.Add(review);

    public void Remove(Review review) => context.Reviews.Remove(review);
}
