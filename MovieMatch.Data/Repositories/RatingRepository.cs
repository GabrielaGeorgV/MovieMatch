using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class RatingRepository(ApplicationDbContext context) : IRatingRepository
{
    public Task<Rating?> FindAsync(
        string userId,
        int movieId,
        CancellationToken cancellationToken = default)
    {
        return context.Ratings.AsTracking().SingleOrDefaultAsync(
            rating => rating.UserId == userId && rating.MovieId == movieId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<RatedMovieGenresData>> GetHighRatingsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await context.Ratings
            .AsNoTracking()
            .Where(rating => rating.UserId == userId && (rating.Value == 4 || rating.Value == 5))
            .Select(rating => new RatedMovieGenresData(
                rating.Value,
                rating.Movie.MovieGenres.Select(link => link.GenreId).ToArray()))
            .ToListAsync(cancellationToken);
    }

    public void Add(Rating rating) => context.Ratings.Add(rating);

    public void Remove(Rating rating) => context.Ratings.Remove(rating);

    public void SetValue(Rating rating, int value, DateTime updatedAtUtc)
    {
        rating.Value = value;
        rating.UpdatedAtUtc = updatedAtUtc;
        context.Entry(rating).Property(item => item.Value).IsModified = true;
    }

    public async Task<MovieRatingSummaryData> GetSummaryAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        var summary = await context.Ratings
            .Where(rating => rating.MovieId == movieId)
            .GroupBy(rating => rating.MovieId)
            .Select(group => new MovieRatingSummaryData(
                group.Average(rating => (double?)rating.Value),
                group.Count()))
            .SingleOrDefaultAsync(cancellationToken);

        return summary ?? new MovieRatingSummaryData(null, 0);
    }
}
