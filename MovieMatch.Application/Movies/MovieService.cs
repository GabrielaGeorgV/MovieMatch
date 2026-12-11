using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data.Repositories;
using MovieMatch.Data.Sessions;
using System.Data;
using MovieMatch.Data.Entities;

namespace MovieMatch.Application.Movies;

public sealed class MovieService(IDataSessionFactory sessionFactory, ICurrentUser currentUser,
    IAccessGuard accessGuard) : IMovieService
{
    public async Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(
        MovieSearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                "The page number must be a positive number.");
        }

        if (query.GenreId is <= 0 || query.LanguageId is <= 0)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                "Genre and language IDs must be positive numbers.");
        }

        var maxYear = DateTime.UtcNow.Year + 2;
        if (query.YearFrom is < 1888 || query.YearFrom > maxYear
            || query.YearTo is < 1888 || query.YearTo > maxYear
            || query.YearFrom > query.YearTo)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                $"Select a valid range between 1888 and {maxYear}.");
        }

        if (query.MaxDuration is < 1 or > 600)
        {
            return Result<PagedResult<MovieCardViewModel>>.ValidationError(
                "Maximum duration must be between 1 and 600 minutes.");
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
                "Select a valid sorting criterion.");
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
                "The movie ID must be a positive number.");
        }


    await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var movie = await session.Movies.FindAsync(movieId, cancellationToken);
        var feedback = movie is null
            ? null
            : await session.Movies.GetPublicFeedbackAsync(movieId, cancellationToken);

        if (movie is null || feedback is null)
        {
            return Result<MovieDetailsViewModel>.NotFound("Movie not found.");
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
    public async Task<Result<MovieAdminEditViewModel>> GetMovieForAdminAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        var accessResult =
            await CheckAdminAccessAsync<MovieAdminEditViewModel>(cancellationToken);

        if (accessResult is not null)
        {
            return accessResult;
        }

        if (movieId <= 0)
        {
            return Result<MovieAdminEditViewModel>.ValidationError(
                "The movie ID must be a positive number.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);

        var movie = await session.Movies.FindAsync(movieId, cancellationToken);

        if (movie is null)
        {
            return Result<MovieAdminEditViewModel>.NotFound(
                "Movie not found.");
        }

        var viewModel = new MovieAdminEditViewModel(
            movie.Id,
            movie.Title,
            movie.ImdbId,
            movie.TmdbId,
            movie.ReleaseYear,
            movie.DurationMinutes,
            movie.Description,
            movie.PosterUrl,
            movie.MovieGenres.Select(link => link.GenreId).ToArray(),
            movie.MovieLanguages.Select(link => link.LanguageId).ToArray());

        return Result<MovieAdminEditViewModel>.Success(viewModel);
    }

    public async Task<Result<int>> CreateMovieAsync(
    MovieWriteModel model,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);

        var accessResult = await CheckAdminAccessAsync<int>(cancellationToken);
        if (accessResult is not null)
        {
            return accessResult;
        }

        var title = model.Title?.Trim();

        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return Result<int>.ValidationError(
                "Title is required and must be no longer than 200 characters.");
        }

        var maxYear = DateTime.UtcNow.Year + 2;

        if (model.ReleaseYear < 1888 || model.ReleaseYear > maxYear)
        {
            return Result<int>.ValidationError(
                $"Year must be between 1888 and {maxYear}.");
        }

        if (model.DurationMinutes is < 1 or > 600)
        {
            return Result<int>.ValidationError(
                "Duration must be between 1 and 600 minutes.");
        }

        if (model.TmdbId is <= 0)
        {
            return Result<int>.ValidationError(
                "TMDb ID must be a positive number.");
        }

        var imdbId = string.IsNullOrWhiteSpace(model.ImdbId)
            ? null
            : model.ImdbId.Trim();

        if (imdbId?.Length > 30)
        {
            return Result<int>.ValidationError(
                "IMDb ID must be no longer than 30 characters.");
        }

        var posterUrl = string.IsNullOrWhiteSpace(model.PosterUrl)
            ? null
            : model.PosterUrl.Trim();

        if (posterUrl?.Length > 2048)
        {
            return Result<int>.ValidationError(
                "Poster URL must be no longer than 2048 characters.");
        }

        if (posterUrl is not null
            && (!Uri.TryCreate(posterUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp
                    && uri.Scheme != Uri.UriSchemeHttps)))
        {
            return Result<int>.ValidationError(
                "Poster URL must be a valid HTTP or HTTPS address.");
        }

        var genreIds = (model.GenreIds ?? Array.Empty<int>())
            .Distinct()
            .ToArray();

        var languageIds = (model.LanguageIds ?? Array.Empty<int>())
            .Distinct()
            .ToArray();

        if (genreIds.Any(id => id <= 0) || languageIds.Any(id => id <= 0))
        {
            return Result<int>.ValidationError(
                "Selected genres and languages must have valid IDs.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);

        var genres = await session.CatalogLookups.GetGenresAsync(cancellationToken);
        var languages = await session.CatalogLookups.GetLanguagesAsync(cancellationToken);

        if (genreIds.Except(genres.Select(item => item.Id)).Any())
        {
            return Result<int>.ValidationError(
                "One or more selected genres do not exist.");
        }

        if (languageIds.Except(languages.Select(item => item.Id)).Any())
        {
            return Result<int>.ValidationError(
                "One or more selected languages do not exist.");
        }

        var movie = new Movie
        {
            Title = title,
            ImdbId = imdbId,
            TmdbId = model.TmdbId,
            ReleaseYear = model.ReleaseYear,
            DurationMinutes = model.DurationMinutes,
            Description = string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim(),
            PosterUrl = posterUrl,
            MovieGenres = genreIds
                .Select(id => new MovieGenre { GenreId = id })
                .ToList(),
            MovieLanguages = languageIds
                .Select(id => new MovieLanguage { LanguageId = id })
                .ToList()
        };

        try
        {
            await session.SaveChangesInTransactionAsync(
                IsolationLevel.Serializable,
                _ =>
                {
                    session.Movies.Add(movie);
                    return Task.CompletedTask;
                },
                cancellationToken);

            return Result<int>.Success(movie.Id);
        }
        catch (DataWriteConflictException)
        {
            return Result<int>.Conflict(
                "A movie with this IMDb ID already exists.");
        }
    }

    public async Task<Result<bool>> UpdateMovieAsync(
    int movieId,
    MovieWriteModel model,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);

        var accessResult = await CheckAdminAccessAsync<bool>(cancellationToken);
        if (accessResult is not null)
        {
            return accessResult;
        }

        if (movieId <= 0)
        {
            return Result<bool>.ValidationError(
                "Invalid movie ID.");
        }

        var title = model.Title?.Trim();
        var maxYear = DateTime.UtcNow.Year + 2;

        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return Result<bool>.ValidationError(
                "Title is required and must be no longer than 200 characters.");
        }

        if (model.ReleaseYear < 1888 || model.ReleaseYear > maxYear)
        {
            return Result<bool>.ValidationError(
                $"Year must be between 1888 and {maxYear}.");
        }

        if (model.DurationMinutes is < 1 or > 600)
        {
            return Result<bool>.ValidationError(
                "Duration must be between 1 and 600 minutes.");
        }

        if (model.TmdbId is <= 0)
        {
            return Result<bool>.ValidationError(
                "TMDb ID must be a positive number.");
        }

        var imdbId = string.IsNullOrWhiteSpace(model.ImdbId)
            ? null
            : model.ImdbId.Trim();

        if (imdbId?.Length > 30)
        {
            return Result<bool>.ValidationError(
                "IMDb ID must be no longer than 30 characters.");
        }

        var posterUrl = string.IsNullOrWhiteSpace(model.PosterUrl)
            ? null
            : model.PosterUrl.Trim();

        if (posterUrl?.Length > 2048)
        {
            return Result<bool>.ValidationError(
                "Poster URL must be no longer than 2048 characters.");
        }

        if (posterUrl is not null
            && (!Uri.TryCreate(posterUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp
                    && uri.Scheme != Uri.UriSchemeHttps)))
        {
            return Result<bool>.ValidationError(
                "Poster URL must be a valid HTTP or HTTPS address.");
        }

        var genreIds = (model.GenreIds ?? Array.Empty<int>())
            .Distinct()
            .ToArray();

        var languageIds = (model.LanguageIds ?? Array.Empty<int>())
            .Distinct()
            .ToArray();

        if (genreIds.Any(id => id <= 0) || languageIds.Any(id => id <= 0))
        {
            return Result<bool>.ValidationError(
                "Selected genres and languages must have valid IDs.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);

        var movie = await session.Movies.FindForUpdateAsync(
            movieId, cancellationToken);

        if (movie is null)
        {
            return Result<bool>.NotFound("Movie not found.");
        }

        var genres = await session.CatalogLookups.GetGenresAsync(cancellationToken);
        var languages = await session.CatalogLookups.GetLanguagesAsync(cancellationToken);

        if (genreIds.Except(genres.Select(item => item.Id)).Any())
        {
            return Result<bool>.ValidationError(
                "One or more selected genres do not exist.");
        }

        if (languageIds.Except(languages.Select(item => item.Id)).Any())
        {
            return Result<bool>.ValidationError(
                "One or more selected languages do not exist.");
        }

        movie.Title = title;
        movie.ImdbId = imdbId;
        movie.TmdbId = model.TmdbId;
        movie.ReleaseYear = model.ReleaseYear;
        movie.DurationMinutes = model.DurationMinutes;
        movie.Description = string.IsNullOrWhiteSpace(model.Description)
            ? null
            : model.Description.Trim();
        movie.PosterUrl = posterUrl;

        movie.MovieGenres.Clear();
        foreach (var genreId in genreIds)
        {
            movie.MovieGenres.Add(new MovieGenre { GenreId = genreId });
        }

        movie.MovieLanguages.Clear();
        foreach (var languageId in languageIds)
        {
            movie.MovieLanguages.Add(new MovieLanguage { LanguageId = languageId });
        }

        try
        {
            await session.SaveChangesInTransactionAsync(
                IsolationLevel.Serializable,
                _ => Task.CompletedTask,
                cancellationToken);

            return Result<bool>.Success(true);
        }
        catch (DataWriteConflictException)
        {
            return Result<bool>.Conflict(
                "A movie with this IMDb ID already exists.");
        }
    }


        public async Task<Result<bool>> DeleteMovieAsync(
        int movieId,
         CancellationToken cancellationToken = default)
        {
            var accessResult = await CheckAdminAccessAsync<bool>(cancellationToken);
            if (accessResult is not null)
            {
                 return accessResult;
            }

            if (movieId <= 0)
            {
                  return Result<bool>.ValidationError("Invalid movie ID.");
            }

            await using var session = await sessionFactory.CreateAsync(cancellationToken);

             var movie = await session.Movies.FindForUpdateAsync(
             movieId, cancellationToken);

             if (movie is null)
             {
                  return Result<bool>.NotFound("Movie not found.");
             }

             try
             {
                  await session.SaveChangesInTransactionAsync(IsolationLevel.Serializable,_ =>
                  {
                     session.Movies.Remove(movie);
                     return Task.CompletedTask;
                  },
                    cancellationToken);

                return Result<bool>.Success(true);
             }
                 catch (DataWriteConflictException)
                 {
                  return Result<bool>.Conflict("The movie cannot be deleted due to a conflict with related data. Please try again.");
                 }
             }


    private async Task<Result<T>?> CheckAdminAccessAsync<T>(
    CancellationToken cancellationToken)
    {
        if (await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return null;
        }

        var userId = await currentUser.GetUserIdAsync(cancellationToken);

        if (string.IsNullOrEmpty(userId))
        {
            return Result<T>.Unauthenticated(
                "You must sign in to your account.");
        }

        return Result<T>.Forbidden(
            "You are not authorized to perform this operation. Administrator role is required.");
    }
}
