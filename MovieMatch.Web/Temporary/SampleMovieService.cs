// ВРЕМЕННА услуга. Прави в паметта това, което истинските услуги ще правят в базата:
// каталог (FR-10–FR-14), страница на филм (FR-11), оценки (FR-20, FR-23), ревюта (FR-21), списъци (FR-22).

using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;

namespace MovieMatch.Web.Temporary;

internal sealed class SampleMovieService(AuthenticationStateProvider authenticationStateProvider, SampleStore store)
    : IMovieService, ILookupService, IRatingService, IReviewService, IListService
{
    private const int MaxReviewLength = 2000;

    private static readonly StringComparer BulgarianTitleComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("bg-BG"), ignoreCase: true);

    // =====================================================================
    // Каталог
    // =====================================================================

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

        // 2. Взимаме филмите заедно с текущата им средна оценка.
        List<(SampleMovie Movie, double? Average)> rows;
        lock (store.Sync)
        {
            rows = SampleData.Movies.Select(m => (Movie: m, Average: Stats(m).Average)).ToList();
        }

        // 3. Филтриране. Всички условия трябва да са изпълнени едновременно.
        IEnumerable<(SampleMovie Movie, double? Average)> movies = rows;

        if (!string.IsNullOrWhiteSpace(query.Title))
            movies = movies.Where(x => x.Movie.Title.Contains(query.Title.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (query.GenreId is int genreId)
            movies = movies.Where(x => x.Movie.GenreIds.Contains(genreId));
        if (query.LanguageId is int languageId)
            movies = movies.Where(x => x.Movie.LanguageIds.Contains(languageId));
        if (query.YearFrom is int yearFrom)
            movies = movies.Where(x => x.Movie.ReleaseYear >= yearFrom);
        if (query.YearTo is int yearTo)
            movies = movies.Where(x => x.Movie.ReleaseYear <= yearTo);
        if (query.MaxDuration is int maxDuration)
            movies = movies.Where(x => x.Movie.Duration <= maxDuration);

        // 4. Подреждане. При равни стойности решава Id. Филми без оценка са винаги накрая.
        var ordered = query.Sort switch
        {
            MovieSort.Year => query.Descending
                ? movies.OrderByDescending(x => x.Movie.ReleaseYear)
                : movies.OrderBy(x => x.Movie.ReleaseYear),
            MovieSort.Duration => query.Descending
                ? movies.OrderByDescending(x => x.Movie.Duration)
                : movies.OrderBy(x => x.Movie.Duration),
            MovieSort.Rating => query.Descending
                ? movies.OrderBy(x => x.Average is null).ThenByDescending(x => x.Average)
                : movies.OrderBy(x => x.Average is null).ThenBy(x => x.Average),
            _ => query.Descending
                ? movies.OrderByDescending(x => x.Movie.Title, BulgarianTitleComparer)
                : movies.OrderBy(x => x.Movie.Title, BulgarianTitleComparer)
        };
        var sorted = ordered.ThenBy(x => x.Movie.Id).ToList();

        // 5. Страница. Общият брой се брои преди да се вземе страницата.
        int page = Math.Max(1, query.Page);
        var items = sorted
            .Skip((page - 1) * MovieSearchQuery.PageSize)
            .Take(MovieSearchQuery.PageSize)
            .Select(x => ToCard(x.Movie, x.Average))
            .ToList();

        return Result<PagedResult<MovieCardViewModel>>.Success(
            new PagedResult<MovieCardViewModel>(items, sorted.Count, page, MovieSearchQuery.PageSize));
    }

    // =====================================================================
    // Страница на филм
    // =====================================================================

    public async Task<Result<MovieDetailsViewModel>> GetMovieAsync(int movieId, CancellationToken ct = default)
    {
        await Task.Delay(150, ct);

        var movie = Find(movieId);
        if (movie is null)
            return Result<MovieDetailsViewModel>.NotFound("Филмът не е намерен.");

        string? me = await CurrentUserNameAsync();

        lock (store.Sync)
        {
            // Първо „събуждаме“ моите данни, за да се появят и примерните ми записи.
            UserData? mine = me is null ? null : store.For(me);

            var reviews = new List<ReviewViewModel>();

            // Ревюта от „други хора“ (неизменни примерни данни).
            reviews.AddRange(SampleData.Reviews
                .Where(r => r.MovieId == movieId && !r.IsMine)
                .Select(r => new ReviewViewModel(r.Id, r.AuthorName, r.CreatedAt, r.UpdatedAt, r.Content, IsMine: false)));

            // Ревюта на потребителите, които са писали в този сайт (включително моето).
            foreach (var (userName, data) in store.AllUsers)
            {
                if (data.Reviews.TryGetValue(movieId, out var review))
                {
                    bool isMine = me is not null && string.Equals(userName, me, StringComparison.OrdinalIgnoreCase);
                    reviews.Add(new ReviewViewModel(
                        review.Id, userName, review.CreatedAt, review.UpdatedAt, review.Content, isMine));
                }
            }

            var orderedReviews = reviews
                .OrderByDescending(r => r.IsMine)       // моето ревю е най-отгоре
                .ThenByDescending(r => r.CreatedAt)     // после най-новите
                .ToList();

            int? myRating = null;
            ListEntry? myList = null;
            if (mine is not null)
            {
                if (mine.Ratings.TryGetValue(movieId, out var rating)) myRating = rating;
                if (mine.Lists.TryGetValue(movieId, out var entry)) myList = entry;
            }

            var (average, count) = Stats(movie);

            return Result<MovieDetailsViewModel>.Success(new MovieDetailsViewModel(
                movie.Id,
                movie.Title,
                movie.ReleaseYear,
                movie.Duration,
                SampleData.Descriptions.GetValueOrDefault(movie.Id),
                PosterUrl: null,
                SampleData.ImdbIds.GetValueOrDefault(movie.Id),
                movie.GenreIds.Select(GenreName).ToList(),
                movie.LanguageIds.Select(LanguageName).ToList(),
                average,
                count,
                orderedReviews,
                myRating,
                myList?.Type,
                myList?.WatchedAt));
        }
    }

    // =====================================================================
    // Оценки (FR-20, FR-23)
    // =====================================================================

    async Task<Result<RatingViewModel>> IRatingService.SetAsync(int movieId, int value, CancellationToken ct)
    {
        await Task.Delay(150, ct);

        string? me = await CurrentUserNameAsync();
        if (me is null)
            return Result<RatingViewModel>.Unauthenticated();

        var movie = Find(movieId);
        if (movie is null)
            return Result<RatingViewModel>.NotFound("Филмът не е намерен.");

        if (value is < 1 or > 5)
            return Result<RatingViewModel>.Invalid("Value", "Оценката трябва да е цяло число от 1 до 5.");

        lock (store.Sync)
        {
            var data = store.For(me);
            data.Ratings[movieId] = value; // една оценка на потребител: новата заменя старата

            // FR-23: оцененият филм отива в „Гледани“. Ако вече е там, датата се пази.
            if (!data.Lists.TryGetValue(movieId, out var entry) || entry.Type != ListType.Watched)
                data.Lists[movieId] = new ListEntry(ListType.Watched, DateTime.Now, WatchedAt: null);

            var (average, count) = Stats(movie);
            return Result<RatingViewModel>.Success(
                new RatingViewModel(movieId, value, average, count, ListType.Watched));
        }
    }

    async Task<Result<bool>> IRatingService.DeleteAsync(int movieId, CancellationToken ct)
    {
        await Task.Delay(150, ct);

        string? me = await CurrentUserNameAsync();
        if (me is null)
            return Result<bool>.Unauthenticated();

        lock (store.Sync)
        {
            // Филмът остава в „Гледани“ (FR-23).
            return store.For(me).Ratings.Remove(movieId)
                ? Result<bool>.Success(true)
                : Result<bool>.NotFound("Нямате оценка за този филм.");
        }
    }

    // =====================================================================
    // Ревюта (FR-21)
    // =====================================================================

    async Task<Result<ReviewViewModel>> IReviewService.SaveAsync(int movieId, string content, CancellationToken ct)
    {
        await Task.Delay(150, ct);

        string? me = await CurrentUserNameAsync();
        if (me is null)
            return Result<ReviewViewModel>.Unauthenticated();

        if (Find(movieId) is null)
            return Result<ReviewViewModel>.NotFound("Филмът не е намерен.");

        string text = (content ?? "").Trim();
        if (text.Length == 0)
            return Result<ReviewViewModel>.Invalid("Content", "Ревюто не може да е празно.");
        if (text.Length > MaxReviewLength)
            return Result<ReviewViewModel>.Invalid("Content", $"Ревюто може да е най-много {MaxReviewLength} символа.");

        lock (store.Sync)
        {
            var data = store.For(me);

            // Едно ревю на потребител за филм: ако има, се редактира.
            var review = data.Reviews.TryGetValue(movieId, out var existing)
                ? existing with { Content = text, UpdatedAt = DateTime.Now }
                : new UserReview(store.NextReviewId(), DateTime.Now, UpdatedAt: null, text);

            data.Reviews[movieId] = review;

            return Result<ReviewViewModel>.Success(new ReviewViewModel(
                review.Id, me, review.CreatedAt, review.UpdatedAt, review.Content, IsMine: true));
        }
    }

    async Task<Result<bool>> IReviewService.DeleteAsync(int movieId, CancellationToken ct)
    {
        await Task.Delay(150, ct);

        string? me = await CurrentUserNameAsync();
        if (me is null)
            return Result<bool>.Unauthenticated();

        lock (store.Sync)
        {
            return store.For(me).Reviews.Remove(movieId)
                ? Result<bool>.Success(true)
                : Result<bool>.NotFound("Нямате ревю за този филм.");
        }
    }

    // =====================================================================
    // Списъци (FR-22)
    // =====================================================================

    public async Task<Result<ListItemViewModel>> MoveAsync(
        int movieId, ListType type, DateOnly? watchedAt, CancellationToken ct = default)
    {
        await Task.Delay(150, ct);

        string? me = await CurrentUserNameAsync();
        if (me is null)
            return Result<ListItemViewModel>.Unauthenticated();

        var movie = Find(movieId);
        if (movie is null)
            return Result<ListItemViewModel>.NotFound("Филмът не е намерен.");

        if (!Enum.IsDefined(type))
            return Result<ListItemViewModel>.Invalid("Type", "Непознат списък.");

        // Дата на гледане има само при „Гледани“.
        if (type != ListType.Watched)
            watchedAt = null;
        if (watchedAt > DateOnly.FromDateTime(DateTime.Today))
            return Result<ListItemViewModel>.Invalid("WatchedAt", "Датата на гледане не може да е в бъдещето.");

        lock (store.Sync)
        {
            var data = store.For(me);

            // Същият списък: само обновяваме датата (без дублиране). Друг списък: преместване.
            var entry = data.Lists.TryGetValue(movieId, out var existing) && existing.Type == type
                ? existing with { WatchedAt = watchedAt }
                : new ListEntry(type, DateTime.Now, watchedAt);

            data.Lists[movieId] = entry;

            return Result<ListItemViewModel>.Success(ToListItem(movie, entry, data));
        }
    }

    public async Task<Result<MyListsViewModel>> GetMyListsAsync(CancellationToken ct = default)
    {
        await Task.Delay(150, ct);

        string? me = await CurrentUserNameAsync();
        if (me is null)
            return Result<MyListsViewModel>.Unauthenticated();

        lock (store.Sync)
        {
            var data = store.For(me);

            var items = data.Lists
                .Select(pair => (Movie: Find(pair.Key), Entry: pair.Value))
                .Where(x => x.Movie is not null)
                .Select(x => ToListItem(x.Movie!, x.Entry, data))
                .ToList();

            // „Искам да гледам“: последно добавените отгоре.
            var wantToWatch = items
                .Where(i => i.Type == ListType.WantToWatch)
                .OrderByDescending(i => i.AddedAt)
                .ToList();

            // „Гледани“: последно гледаните отгоре (ако няма дата — по датата на добавяне).
            var watched = items
                .Where(i => i.Type == ListType.Watched)
                .OrderByDescending(i => i.WatchedAt?.ToDateTime(TimeOnly.MinValue) ?? i.AddedAt)
                .ThenByDescending(i => i.AddedAt)
                .ToList();

            return Result<MyListsViewModel>.Success(new MyListsViewModel(wantToWatch, watched));
        }
    }

    public async Task<Result<bool>> RemoveAsync(int movieId, CancellationToken ct = default)
    {
        await Task.Delay(150, ct);

        string? me = await CurrentUserNameAsync();
        if (me is null)
            return Result<bool>.Unauthenticated();

        lock (store.Sync)
        {
            // Оценката и ревюто остават (FR-22).
            return store.For(me).Lists.Remove(movieId)
                ? Result<bool>.Success(true)
                : Result<bool>.NotFound("Филмът не е в списъците ви.");
        }
    }

    // =====================================================================
    // Жанрове и езици за падащите менюта
    // =====================================================================

    public Task<IReadOnlyList<LookupItem>> GetGenresAsync(CancellationToken ct = default) =>
        Task.FromResult(SampleData.Genres);

    public Task<IReadOnlyList<LookupItem>> GetLanguagesAsync(CancellationToken ct = default) =>
        Task.FromResult(SampleData.Languages);

    // =====================================================================
    // Помощни
    // =====================================================================

    private async Task<string?> CurrentUserNameAsync()
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated == true ? user.Identity.Name : null;
    }

    private static SampleMovie? Find(int movieId) =>
        SampleData.Movies.FirstOrDefault(m => m.Id == movieId);

    /// <summary>
    /// Средна оценка и брой оценки: измислените „чужди“ оценки + оценките на потребителите в сайта.
    /// Викай само вътре в lock (store.Sync).
    /// </summary>
    private (double? Average, int Count) Stats(SampleMovie movie)
    {
        double sum = 0;
        int count = 0;

        if (movie.AverageRating is double sampleAverage)
        {
            int sampleCount = 2 + movie.Id % 4; // измислен брой „чужди“ оценки (малък, за да личи всяка нова)
            sum = sampleAverage * sampleCount;
            count = sampleCount;
        }

        foreach (var (_, data) in store.AllUsers)
        {
            if (data.Ratings.TryGetValue(movie.Id, out var rating))
            {
                sum += rating;
                count++;
            }
        }

        return count == 0 ? (null, 0) : (sum / count, count);
    }

    /// <summary>Викай само вътре в lock (store.Sync).</summary>
    private ListItemViewModel ToListItem(SampleMovie movie, ListEntry entry, UserData data) => new(
        ToCard(movie, Stats(movie).Average),
        entry.Type,
        entry.AddedAt,
        entry.WatchedAt,
        data.Ratings.TryGetValue(movie.Id, out var rating) ? rating : null);

    private static string GenreName(int id) => SampleData.Genres.First(g => g.Id == id).Name;

    private static string LanguageName(int id) => SampleData.Languages.First(l => l.Id == id).Name;

    private static MovieCardViewModel ToCard(SampleMovie m, double? average) => new(
        m.Id,
        m.Title,
        m.ReleaseYear,
        m.Duration,
        m.GenreIds.Select(GenreName).ToList(),
        PosterUrl: null,
        average);
}
