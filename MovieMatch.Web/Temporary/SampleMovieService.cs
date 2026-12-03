// ВРЕМЕННА услуга. Прави в паметта това, което истинската ще прави в базата:
// филтри (FR-12), подреждане и страници по 20 (FR-13), данни за един филм (FR-11).

using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;

namespace MovieMatch.Web.Temporary;

internal sealed class SampleMovieService(AuthenticationStateProvider authenticationStateProvider)
    : IMovieService, ILookupService
{
    private static readonly StringComparer BulgarianTitleComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("bg-BG"), ignoreCase: true);

    public async Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(
        MovieSearchQuery query, CancellationToken ct = default)
    {
        // Малко изчакване, за да се вижда състоянието „Зареждане…“, както с истинска база.
        await Task.Delay(150, ct);

        // 1. Проверка на входа.
        var errors = new Dictionary<string, string>();
        int maxYear = DateTime.Today.Year + 2;

        if (query.YearFrom is < 1888 || query.YearFrom > maxYear)
            errors[nameof(query.YearFrom)] = $"Годината трябва да е между 1888 и {maxYear}.";
        if (query.YearTo is < 1888 || query.YearTo > maxYear)
            errors[nameof(query.YearTo)] = $"Годината трябва да е между 1888 и {maxYear}.";
        if (query.YearFrom is int from && query.YearTo is int to && from > to)
            errors[nameof(query.YearTo)] = "Крайната година не може да е преди началната.";
        if (query.MaxDuration is < 1 or > 600)
            errors[nameof(query.MaxDuration)] = "Продължителността трябва да е между 1 и 600 минути.";

        if (errors.Count > 0)
            return Result<PagedResult<MovieCardViewModel>>.Validation("Проверете избраните филтри.", errors);

        // 2. Филтриране. Всички условия трябва да са изпълнени едновременно.
        IEnumerable<SampleMovie> movies = SampleData.Movies;

        if (!string.IsNullOrWhiteSpace(query.Title))
            movies = movies.Where(m => m.Title.Contains(query.Title.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (query.GenreId is int genreId)
            movies = movies.Where(m => m.GenreIds.Contains(genreId));
        if (query.LanguageId is int languageId)
            movies = movies.Where(m => m.LanguageIds.Contains(languageId));
        if (query.YearFrom is int yearFrom)
            movies = movies.Where(m => m.ReleaseYear >= yearFrom);
        if (query.YearTo is int yearTo)
            movies = movies.Where(m => m.ReleaseYear <= yearTo);
        if (query.MaxDuration is int maxDuration)
            movies = movies.Where(m => m.Duration <= maxDuration);

        // 3. Подреждане. При равни стойности решава Id. Филми без оценка са винаги накрая.
        IOrderedEnumerable<SampleMovie> ordered = query.Sort switch
        {
            MovieSort.Year => query.Descending
                ? movies.OrderByDescending(m => m.ReleaseYear)
                : movies.OrderBy(m => m.ReleaseYear),
            MovieSort.Duration => query.Descending
                ? movies.OrderByDescending(m => m.Duration)
                : movies.OrderBy(m => m.Duration),
            MovieSort.Rating => query.Descending
                ? movies.OrderBy(m => m.AverageRating is null).ThenByDescending(m => m.AverageRating)
                : movies.OrderBy(m => m.AverageRating is null).ThenBy(m => m.AverageRating),
            _ => query.Descending
                ? movies.OrderByDescending(m => m.Title, BulgarianTitleComparer)
                : movies.OrderBy(m => m.Title, BulgarianTitleComparer)
        };
        var sorted = ordered.ThenBy(m => m.Id).ToList();

        // 4. Страница. Общият брой се брои преди да се вземе страницата.
        int page = Math.Max(1, query.Page);
        var items = sorted
            .Skip((page - 1) * MovieSearchQuery.PageSize)
            .Take(MovieSearchQuery.PageSize)
            .Select(ToCard)
            .ToList();

        return Result<PagedResult<MovieCardViewModel>>.Success(
            new PagedResult<MovieCardViewModel>(items, sorted.Count, page, MovieSearchQuery.PageSize));
    }

    public async Task<Result<MovieDetailsViewModel>> GetMovieAsync(int movieId, CancellationToken ct = default)
    {
        await Task.Delay(150, ct);

        var movie = SampleData.Movies.FirstOrDefault(m => m.Id == movieId);
        if (movie is null)
            return Result<MovieDetailsViewModel>.NotFound("Филмът не е намерен.");

        // Кой е влязъл? Гостът не вижда лични данни и „моите“ ревюта не са негови.
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        bool isAuthenticated = user.Identity?.IsAuthenticated == true;
        string myName = user.Identity?.Name ?? "Вие";

        var reviews = SampleData.Reviews
            .Where(r => r.MovieId == movieId)
            .Where(r => isAuthenticated || !r.IsMine)      // гостът не вижда „моето“ примерно ревю
            .OrderByDescending(r => r.IsMine)              // моето ревю е най-отгоре
            .ThenByDescending(r => r.CreatedAt)            // после най-новите
            .Select(r => new ReviewViewModel(
                r.Id,
                r.IsMine ? myName : r.AuthorName,
                r.CreatedAt,
                r.UpdatedAt,
                r.Content,
                r.IsMine))
            .ToList();

        var mine = isAuthenticated && SampleData.MyData.TryGetValue(movieId, out var data)
            ? data
            : (Rating: (int?)null, List: (ListType?)null, WatchedAt: (DateOnly?)null);

        var details = new MovieDetailsViewModel(
            movie.Id,
            movie.Title,
            movie.ReleaseYear,
            movie.Duration,
            SampleData.Descriptions.GetValueOrDefault(movie.Id),
            PosterUrl: null,
            SampleData.ImdbIds.GetValueOrDefault(movie.Id),
            movie.GenreIds.Select(GenreName).ToList(),
            movie.LanguageIds.Select(id => SampleData.Languages.First(l => l.Id == id).Name).ToList(),
            movie.AverageRating,
            RatingCount: movie.AverageRating is null ? 0 : 12 + movie.Id * 37 % 180, // измислен брой
            reviews,
            mine.Rating,
            mine.List,
            mine.WatchedAt);

        return Result<MovieDetailsViewModel>.Success(details);
    }

    public Task<IReadOnlyList<LookupItem>> GetGenresAsync(CancellationToken ct = default) =>
        Task.FromResult(SampleData.Genres);

    public Task<IReadOnlyList<LookupItem>> GetLanguagesAsync(CancellationToken ct = default) =>
        Task.FromResult(SampleData.Languages);

    private static string GenreName(int id) => SampleData.Genres.First(g => g.Id == id).Name;

    private static MovieCardViewModel ToCard(SampleMovie m) => new(
        m.Id,
        m.Title,
        m.ReleaseYear,
        m.Duration,
        m.GenreIds.Select(GenreName).ToList(),
        PosterUrl: null,
        m.AverageRating);
}
