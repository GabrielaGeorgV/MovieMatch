using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class MovieRepository(ApplicationDbContext context) : IMovieRepository
{
    public void Add(Movie movie) => context.Movies.Add(movie);

    public async Task<bool> DeleteAsync(int movieId, CancellationToken cancellationToken = default)
    {
        var deleted = await context.Movies.Where(movie => movie.Id == movieId)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    public async Task<MovieDataPage> SearchAsync(
        MovieFilter filter,
        CancellationToken cancellationToken = default)
    {

        var movies = ApplyViewingFilters(
            context.Movies.AsNoTracking(),
            filter.LanguageId, filter.YearFrom, filter.YearTo, filter.MaxDuration);

        if (!string.IsNullOrEmpty(filter.Title))
        {
            var title = filter.Title;
            movies = movies.Where(movie => movie.Title.Contains(title));
        }

        if (filter.GenreId is int genreId)
        {
            movies = movies.Where(movie => movie.MovieGenres.Any(link => link.GenreId == genreId));
        }

        var totalCount = await movies.CountAsync(cancellationToken);
        var offset = ((long)filter.Page - 1) * filter.PageSize;
        if (offset >= totalCount)
        {
            return new MovieDataPage([], totalCount);
        }

        var averages = context.Ratings
            .GroupBy(rating => rating.MovieId)
            .Select(group => new
            {
                MovieId = group.Key,
                AverageRating = group.Average(rating => (double?)rating.Value)
            });

        var results =
            from movie in movies
            join average in averages on movie.Id equals average.MovieId into movieAverages
            from average in movieAverages.DefaultIfEmpty()
            select new { Movie = movie, average.AverageRating };

        var ordered = (filter.Sort, filter.Descending) switch
        {
            (MovieSearchOrder.Title, false) => results.OrderBy(item => item.Movie.Title),
            (MovieSearchOrder.Title, true) => results.OrderByDescending(item => item.Movie.Title),
            (MovieSearchOrder.Year, false) => results.OrderBy(item => item.Movie.ReleaseYear),
            (MovieSearchOrder.Year, true) => results.OrderByDescending(item => item.Movie.ReleaseYear),
            (MovieSearchOrder.Duration, false) => results.OrderBy(item => item.Movie.DurationMinutes),
            (MovieSearchOrder.Duration, true) => results.OrderByDescending(item => item.Movie.DurationMinutes),
            (MovieSearchOrder.Rating, false) => results
                .OrderBy(item => item.AverageRating == null)
                .ThenBy(item => item.AverageRating),
            (MovieSearchOrder.Rating, true) => results
                .OrderBy(item => item.AverageRating == null)
                .ThenByDescending(item => item.AverageRating),
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter.Sort, "Unknown movie sort order.")
        };

        var items = await ordered
            .ThenBy(item => item.Movie.Id)
            .Skip((int)offset)
            .Take(filter.PageSize)
            .Select(item => new MovieCardData(
                item.Movie.Id,
                item.Movie.Title,
                item.Movie.ReleaseYear,
                item.Movie.DurationMinutes,
                item.Movie.MovieGenres
                    .OrderBy(link => link.Genre.Name)
                    .ThenBy(link => link.GenreId)
                    .Select(link => link.Genre.Name)
                    .ToArray(),
                item.Movie.PosterUrl,
                item.AverageRating))
            .ToListAsync(cancellationToken);

        return new MovieDataPage(items, totalCount);
    }

    public async Task<IReadOnlyList<MovieRecommendationData>> GetRecommendationCandidatesAsync(
        string userId,
        RecommendationFilter filter,
        CancellationToken cancellationToken = default)
    {
        var movies = ApplyViewingFilters(
            context.Movies.AsNoTracking(),
            filter.LanguageId, filter.YearFrom, filter.YearTo, filter.MaxDuration)
            .Where(movie => !context.WatchlistItems.Any(item =>
                item.UserId == userId && item.MovieId == movie.Id && item.ListType == ListType.Watched));

        return await movies.Select(movie => new MovieRecommendationData(
            movie.Id,
            movie.Title,
            movie.ReleaseYear,
            movie.DurationMinutes,
            movie.MovieGenres
                .OrderBy(link => link.Genre.Name)
                .ThenBy(link => link.GenreId)
                .Select(link => new CatalogLookupItem(link.GenreId, link.Genre.Name))
                .ToArray(),
            movie.PosterUrl,
            context.Ratings
                .Where(rating => rating.MovieId == movie.Id)
                .Average(rating => (double?)rating.Value),
            context.WatchlistItems
                .Where(item => item.UserId == userId && item.MovieId == movie.Id
                    && item.ListType == ListType.WantToWatch)
                .Select(item => (ListType?)item.ListType)
                .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public Task<Movie?> FindAsync(int movieId, CancellationToken cancellationToken = default)
    {
        return context.Movies
            .AsNoTracking()
            .Include(movie => movie.MovieGenres)
                .ThenInclude(link => link.Genre)
            .Include(movie => movie.MovieLanguages)
                .ThenInclude(link => link.Language)
            .AsSingleQuery()
            .SingleOrDefaultAsync(movie => movie.Id == movieId, cancellationToken);
    }

    public Task<Movie?> FindForUpdateAsync(int movieId, CancellationToken cancellationToken = default)
    {
        return context.Movies
            .AsTracking()
            .Include(movie => movie.MovieGenres)
            .Include(movie => movie.MovieLanguages)
            .AsSplitQuery()
            .SingleOrDefaultAsync(movie => movie.Id == movieId, cancellationToken);
    }

    public Task<bool> ExistsAsync(int movieId, CancellationToken cancellationToken = default)
    {
        return context.Movies.AnyAsync(movie => movie.Id == movieId, cancellationToken);
    }

    public Task<MoviePublicFeedbackData?> GetPublicFeedbackAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        return context.Movies
            .AsNoTracking()
            .Where(movie => movie.Id == movieId)
            .Select(movie => new MoviePublicFeedbackData(
                context.Ratings
                    .Where(rating => rating.MovieId == movie.Id)
                    .Average(rating => (double?)rating.Value),
                context.Ratings.Count(rating => rating.MovieId == movie.Id),
                context.Reviews
                    .Where(review => review.MovieId == movie.Id)
                    .OrderByDescending(review => review.CreatedAtUtc)
                    .ThenByDescending(review => review.Id)
                    .Select(review => new MovieReviewData(
                        review.Id,
                        context.Users
                            .Where(user => user.Id == review.UserId)
                            .Select(user => user.DisplayName)
                            .FirstOrDefault(),
                        review.Text,
                        review.CreatedAtUtc,
                        review.UpdatedAtUtc))
                    .ToArray()))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<MoviePersonalDetailsData?> GetPersonalDetailsAsync(
        int movieId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var details =
            from movie in context.Movies.AsNoTracking()
            where movie.Id == movieId
            join item in context.WatchlistItems.Where(item => item.UserId == userId)
                on movie.Id equals item.MovieId into listItems
            from item in listItems.DefaultIfEmpty()
            select new MoviePersonalDetailsData(
                context.Ratings
                    .Where(rating => rating.MovieId == movie.Id && rating.UserId == userId)
                    .Select(rating => (int?)rating.Value)
                    .FirstOrDefault(),
                (ListType?)item.ListType,
                item.WatchedAt,
                context.Reviews
                    .Where(review => review.MovieId == movie.Id && review.UserId == userId)
                    .Select(review => (int?)review.Id)
                    .FirstOrDefault());

        return details.SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> HasUserDataAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        return await context.Ratings.AnyAsync(
                   rating => rating.MovieId == movieId,
                   cancellationToken)
            || await context.Reviews.AnyAsync(
                   review => review.MovieId == movieId,
                   cancellationToken)
            || await context.WatchlistItems.AnyAsync(
                   item => item.MovieId == movieId,
                   cancellationToken);
    }

    public void Remove(Movie movie)
    {
        context.Movies.Remove(movie);
    }

    private static IQueryable<Movie> ApplyViewingFilters(
        IQueryable<Movie> movies,
        int? languageId,
        int? yearFrom,
        int? yearTo,
        int? maxDuration)
    {
        if (languageId is int selectedLanguageId)
        {
            movies = movies.Where(movie => movie.MovieLanguages.Any(link => link.LanguageId == selectedLanguageId));
        }

        if (yearFrom is int firstYear)
        {
            movies = movies.Where(movie => movie.ReleaseYear >= firstYear);
        }

        if (yearTo is int lastYear)
        {
            movies = movies.Where(movie => movie.ReleaseYear <= lastYear);
        }

        if (maxDuration is int durationLimit)
        {
            movies = movies.Where(movie => movie.DurationMinutes <= durationLimit);
        }

        return movies;
    }


}
