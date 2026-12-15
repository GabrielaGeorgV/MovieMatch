using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data.Repositories;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Movies;

public sealed class MovieService(IDataSessionFactory sessionFactory, ICurrentUser currentUser) : IMovieService
{
    public async Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(
        MovieSearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                "Номерът на страницата трябва да е положително число.");
        }

        if (query.GenreId is <= 0 || query.LanguageId is <= 0)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                "Идентификаторите на жанра и езика трябва да са положителни числа.");
        }

        var maxYear = DateTime.UtcNow.Year + 2;
        if (query.YearFrom is < 1888 || query.YearFrom > maxYear
            || query.YearTo is < 1888 || query.YearTo > maxYear
            || query.YearFrom > query.YearTo)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                $"Избери валиден период между 1888 и {maxYear} г.");
        }

        if (query.MaxDuration is < 1 or > 600)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                "Максималната продължителност трябва да е между 1 и 600 минути.");
        }

        MovieSearchOrder? sort = query.Sort switch
        {
            MovieSort.Title => MovieSearchOrder.Title,
            MovieSort.Year => MovieSearchOrder.Year,
            MovieSort.Rating => MovieSearchOrder.Rating,
            MovieSort.Duration => MovieSearchOrder.Duration,
            _ => null
        };

        if (sort is null)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                "Избери валиден критерий за сортиране.");
        }

        var filter = new MovieFilter(
            query.Title?.Trim(),
            query.GenreId,
            query.LanguageId,
            query.YearFrom,
            query.YearTo,
            query.MaxDuration,
            sort.Value,
            query.Descending,
            query.Page,
            MovieSearchQuery.PageSize);

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var page = await session.Movies.SearchAsync(filter, cancellationToken);
        var items = page.Items.Select(movie => new MovieCardViewModel(
            movie.Id,
            movie.Title,
            movie.ReleaseYear,
            movie.DurationMinutes,
            movie.Genres,
            movie.PosterUrl,
            movie.AverageRating)).ToArray();

        return Result<PagedResult<MovieCardViewModel>>.Success(
            new PagedResult<MovieCardViewModel>(items, page.TotalCount, filter.Page, filter.PageSize));
    }

    public async Task<Result<MovieDetailsViewModel>> GetMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        if (movieId <= 0)
        {
            return Result<MovieDetailsViewModel>.ValidationError(
                "Идентификаторът на филма трябва да е положително число.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var movie = await session.Movies.FindAsync(movieId, cancellationToken);
        var feedback = movie is null
            ? null
            : await session.Movies.GetPublicFeedbackAsync(movieId, cancellationToken);

        if (movie is null || feedback is null)
        {
            return Result<MovieDetailsViewModel>.NotFound("Филмът не е намерен.");
        }

        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        var personal = string.IsNullOrEmpty(userId)
            ? null
            : await session.Movies.GetPersonalDetailsAsync(movieId, userId, cancellationToken);

        var genres = movie.MovieGenres
            .OrderBy(link => link.Genre.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(link => link.GenreId)
            .Select(link => new MovieLookupViewModel(link.GenreId, link.Genre.Name))
            .ToArray();

        var languages = movie.MovieLanguages
            .OrderBy(link => link.Language.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(link => link.LanguageId)
            .Select(link => new MovieLookupViewModel(link.LanguageId, link.Language.Name))
            .ToArray();

        var reviews = feedback.Reviews
            .Select(review => MovieReviewViewModel.FromStoredReview(
                review.Id,
                review.AuthorDisplayName,
                review.Text,
                review.CreatedAtUtc,
                review.UpdatedAtUtc,
                review.Id == personal?.ReviewId))
            .ToArray();

        return Result<MovieDetailsViewModel>.Success(new MovieDetailsViewModel(
            movie.Id,
            movie.Title,
            movie.ReleaseYear,
            movie.DurationMinutes,
            movie.Description,
            movie.PosterUrl,
            genres,
            languages,
            feedback.AverageRating,
            feedback.RatingCount,
            reviews)
        {
            MyRating = personal?.Rating,
            MyListType = personal?.ListType,
            MyWatchedAt = personal?.WatchedAt
        });
    }
}
