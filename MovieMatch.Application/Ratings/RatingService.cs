using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data.Entities;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Ratings;

public sealed class RatingService(IDataSessionFactory sessionFactory, ICurrentUser currentUser)
    : IRatingService
{
    public async Task<Result<RatingViewModel>> SetAsync(
        int movieId,
        int value,
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<RatingViewModel>.Unauthenticated("Влез в профила си, за да оцениш филм.");
        }

        if (movieId <= 0)
        {
            return Result<RatingViewModel>.ValidationError(
                "Идентификаторът на филма трябва да е положително число.");
        }

        if (value is < 1 or > 5)
        {
            return Result<RatingViewModel>.ValidationError(
                "Оценката трябва да е цяло число от 1 до 5.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        if (!await session.Movies.ExistsAsync(movieId, cancellationToken))
        {
            return Result<RatingViewModel>.NotFound("Филмът не е намерен.");
        }

        var now = DateTime.UtcNow;
        var rating = await session.Ratings.FindAsync(userId, movieId, cancellationToken);
        if (rating is null)
        {
            session.Ratings.Add(new Rating
            {
                UserId = userId,
                MovieId = movieId,
                Value = value,
                CreatedAtUtc = now
            });
        }
        else
        {
            session.Ratings.SetValue(rating, value, now);
        }

        var item = await session.Lists.FindAsync(userId, movieId, cancellationToken);
        if (item is null)
        {
            session.Lists.Add(new WatchlistItem
            {
                UserId = userId,
                MovieId = movieId,
                ListType = ListType.Watched,
                AddedAtUtc = now
            });
        }
        else
        {
            session.Lists.MarkWatched(item);
        }

        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<RatingViewModel>.Conflict(
                "Данните за филма са променени. Опитай да запишеш оценката отново.");
        }

        var summary = await session.Ratings.GetSummaryAsync(movieId, cancellationToken);
        return Result<RatingViewModel>.Success(new RatingViewModel(
            movieId,
            value,
            summary.AverageRating,
            summary.RatingCount,
            ListType.Watched));
    }
}
