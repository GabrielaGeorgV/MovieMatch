using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Application.Movies;
using MovieMatch.Data.Entities;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Lists;

public sealed class ListService(IDataSessionFactory sessionFactory, ICurrentUser currentUser)
    : IListService
{
    public async Task<Result<ListItemViewModel>> MoveAsync(
        int movieId,
        ListType type,
        DateOnly? watchedAt = null,
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<ListItemViewModel>.Unauthenticated(
                "Влез в профила си, за да управляваш списъците си.");
        }

        if (movieId <= 0)
        {
            return Result<ListItemViewModel>.ValidationError(
                "Идентификаторът на филма трябва да е положително число.");
        }

        if (!Enum.IsDefined(type))
        {
            return Result<ListItemViewModel>.ValidationError("Непознат списък.");
        }

        var viewingDate = type == ListType.Watched ? watchedAt : null;
        if (viewingDate > DateOnly.FromDateTime(DateTime.Today))
        {
            return Result<ListItemViewModel>.ValidationError(
                "Датата на гледане не може да е в бъдещето.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var movie = await session.Movies.FindAsync(movieId, cancellationToken);
        if (movie is null)
        {
            return Result<ListItemViewModel>.NotFound("Филмът не е намерен.");
        }

        var item = await session.Lists.FindAsync(userId, movieId, cancellationToken);
        if (item is null)
        {
            item = new WatchlistItem
            {
                UserId = userId,
                MovieId = movieId,
                ListType = type,
                WatchedAt = viewingDate
            };
            session.Lists.Add(item);
        }
        else
        {
            session.Lists.SetState(item, type, viewingDate);
        }

        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<ListItemViewModel>.Conflict(
                "Списъкът е променен. Обнови страницата и опитай отново.");
        }

        var myRating = await session.Ratings.FindAsync(userId, movieId, cancellationToken);
        var summary = await session.Ratings.GetSummaryAsync(movieId, cancellationToken);
        var genres = movie.MovieGenres
            .OrderBy(link => link.Genre.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(link => link.GenreId)
            .Select(link => link.Genre.Name)
            .ToArray();
        var card = new MovieCardViewModel(
            movie.Id,
            movie.Title,
            movie.ReleaseYear,
            movie.DurationMinutes,
            genres,
            movie.PosterUrl,
            summary.AverageRating);

        return Result<ListItemViewModel>.Success(new ListItemViewModel(
            card,
            item.ListType,
            DateTime.SpecifyKind(item.AddedAtUtc, DateTimeKind.Utc),
            item.WatchedAt,
            myRating?.Value));
    }
}
