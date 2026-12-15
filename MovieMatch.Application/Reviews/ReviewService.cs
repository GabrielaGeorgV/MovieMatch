using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Application.Movies;
using MovieMatch.Data.Entities;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Reviews;

public sealed class ReviewService(IDataSessionFactory sessionFactory, ICurrentUser currentUser)
    : IReviewService
{
    public async Task<Result<MovieReviewViewModel>> SaveAsync(
        int movieId,
        string? content,
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<MovieReviewViewModel>.Unauthenticated(
                "Влез в профила си, за да напишеш ревю.");
        }

        if (movieId <= 0)
        {
            return Result<MovieReviewViewModel>.ValidationError(
                "Идентификаторът на филма трябва да е положително число.");
        }

        var text = content?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 2000)
        {
            return Result<MovieReviewViewModel>.ValidationError(
                "Ревюто трябва да е между 1 и 2000 символа.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        if (!await session.Movies.ExistsAsync(movieId, cancellationToken))
        {
            return Result<MovieReviewViewModel>.NotFound("Филмът не е намерен.");
        }

        var authorDisplayName = await session.Reviews.GetAuthorDisplayNameAsync(userId, cancellationToken);
        var review = await session.Reviews.FindAsync(userId, movieId, cancellationToken);
        if (review is null)
        {
            review = new Review
            {
                UserId = userId,
                MovieId = movieId,
                Text = text
            };
            session.Reviews.Add(review);
        }
        else if (review.Text != text)
        {
            review.Text = text;
            review.UpdatedAtUtc = DateTime.UtcNow;
        }

        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<MovieReviewViewModel>.Conflict(
                "Данните за ревюто са променени. Обнови страницата и опитай отново.");
        }

        return Result<MovieReviewViewModel>.Success(MovieReviewViewModel.FromStoredReview(
            review.Id,
            authorDisplayName,
            review.Text,
            review.CreatedAtUtc,
            review.UpdatedAtUtc,
            isMine: true));
    }

    public async Task<Result<bool>> DeleteAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<bool>.Unauthenticated("Влез в профила си, за да изтриеш свое ревю.");
        }

        if (movieId <= 0)
        {
            return Result<bool>.ValidationError(
                "Идентификаторът на филма трябва да е положително число.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var review = await session.Reviews.FindAsync(userId, movieId, cancellationToken);
        if (review is null)
        {
            return Result<bool>.NotFound("Нямаш ревю за този филм.");
        }

        session.Reviews.Remove(review);
        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<bool>.Conflict(
                "Данните за ревюто са променени. Обнови страницата и опитай отново.");
        }

        return Result<bool>.Success(true);
    }
}
