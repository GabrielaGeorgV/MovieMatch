using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Application.Movies;
using MovieMatch.Data.Entities;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Lists;

public sealed class ListService(IDataSessionFactory sessionFactory, ICurrentUser currentUser)
    : IListService
{
    public async Task<Result<MyListsViewModel>> GetMyListsAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<MyListsViewModel>.Unauthenticated(
                "Влез в профила си, за да видиш списъците си.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var data = await session.Lists.GetItemsAsync(userId, cancellationToken);
        var items = data.Select(item => new ListItemViewModel(
            new MovieCardViewModel(
                item.Movie.Id,
                item.Movie.Title,
                item.Movie.ReleaseYear,
                item.Movie.DurationMinutes,
                item.Movie.Genres,
                item.Movie.PosterUrl,
                item.Movie.AverageRating),
            item.Type,
            DateTime.SpecifyKind(item.AddedAtUtc, DateTimeKind.Utc),
            item.WatchedAt,
            item.MyRating)).ToArray();

        var wantToWatch = items
            .Where(item => item.Type == ListType.WantToWatch)
            .OrderByDescending(item => item.AddedAt)
            .ThenBy(item => item.Movie.Id)
            .ToArray();

        var watched = items
            .Where(item => item.Type == ListType.Watched)
            .OrderByDescending(item => item.WatchedAt?.ToDateTime(TimeOnly.MinValue) ?? item.AddedAt)
            .ThenByDescending(item => item.AddedAt)
            .ThenBy(item => item.Movie.Id)
            .ToArray();

        return Result<MyListsViewModel>.Success(new MyListsViewModel(wantToWatch, watched));
    }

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

    public async Task<Result<bool>> RemoveAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<bool>.Unauthenticated(
                "Влез в профила си, за да управляваш списъците си.");
        }

        if (movieId <= 0)
        {
            return Result<bool>.ValidationError(
                "Идентификаторът на филма трябва да е положително число.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var item = await session.Lists.FindAsync(userId, movieId, cancellationToken);
        if (item is null)
        {
            return Result<bool>.NotFound("Филмът не е в списъците ти.");
        }

        session.Lists.Remove(item);
        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<bool>.Conflict(
                "Списъкът е променен. Обнови страницата и опитай отново.");
        }

        return Result<bool>.Success(true);
    }
}
