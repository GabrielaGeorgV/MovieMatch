// ВРЕМЕННО „хранилище“ в паметта. Помни каталога, оценките, ревютата, списъците и администраторите,
// докато сайтът работи. При рестарт (F5 във Visual Studio) всичко се връща в началното положение.
// Истинската база ще я направи Член 1.

namespace MovieMatch.Web.Temporary;

internal sealed record ListEntry(ListType Type, DateTime AddedAt, DateOnly? WatchedAt);

internal sealed record UserReview(int Id, DateTime CreatedAt, DateTime? UpdatedAt, string Content);

/// <summary>Личните данни на един потребител.</summary>
internal sealed class UserData
{
    public Dictionary<int, int> Ratings { get; } = new();          // movieId → оценка 1–5
    public Dictionary<int, ListEntry> Lists { get; } = new();      // movieId → списък
    public Dictionary<int, UserReview> Reviews { get; } = new();   // movieId → ревю
    public HashSet<int> PreferredGenres { get; } = new();          // любими жанрове (без повторения)
}

internal sealed class SampleStore
{
    // Само една нишка може да чете или пише в даден момент. Всичко по-долу се ползва вътре в lock (Sync).
    public object Sync { get; } = new();

    /// <summary>Каталогът. Администрацията добавя, променя и трие филми тук.</summary>
    public List<SampleMovie> Movies { get; }

    /// <summary>Жанровете. Администрацията ги добавя, преименува и трие.</summary>
    public List<LookupItem> Genres { get; }

    /// <summary>Id-тата на администраторите (временно, докато Член 5 направи ролите).</summary>
    public HashSet<string> AdminUserIds { get; } = new();

    private readonly Dictionary<string, UserData> users = new(StringComparer.OrdinalIgnoreCase);
    private int nextReviewId = 1000;
    private int nextMovieId;
    private int nextGenreId;

    public SampleStore()
    {
        // Начално състояние от SampleData, заедно с описанията и IMDb идентификаторите.
        Movies = SampleData.Movies
            .Select(m => m with
            {
                Description = SampleData.Descriptions.GetValueOrDefault(m.Id),
                ImdbId = SampleData.ImdbIds.GetValueOrDefault(m.Id),
                TmdbId = SampleData.TmdbIds.TryGetValue(m.Id, out var tmdbId) ? tmdbId : null
            })
            .ToList();
        Genres = SampleData.Genres.ToList();

        nextMovieId = Movies.Max(m => m.Id);
        nextGenreId = Genres.Max(g => g.Id);
    }

    public int NextReviewId() => ++nextReviewId;
    public int NextMovieId() => ++nextMovieId;
    public int NextGenreId() => ++nextGenreId;

    /// <summary>
    /// Данните на потребителя. Новият потребител получава няколко примерни записа,
    /// за да не е всичко празно.
    /// </summary>
    public UserData For(string userName)
    {
        if (users.TryGetValue(userName, out var data))
            return data;

        data = new UserData();
        foreach (var (movieId, sample) in SampleData.MyData)
        {
            if (Movies.All(m => m.Id != movieId))
                continue; // филмът е изтрит от администратор

            if (sample.Rating is int rating)
                data.Ratings[movieId] = rating;
            if (sample.List is ListType list)
                data.Lists[movieId] = new ListEntry(list, DateTime.Now.AddDays(-movieId), sample.WatchedAt);
        }
        foreach (var review in SampleData.Reviews.Where(r => r.IsMine && Movies.Any(m => m.Id == r.MovieId)))
            data.Reviews[review.MovieId] = new UserReview(review.Id, review.CreatedAt, review.UpdatedAt, review.Content);

        users[userName] = data;
        return data;
    }

    /// <summary>Всички потребители, които имат данни.</summary>
    public IEnumerable<KeyValuePair<string, UserData>> AllUsers => users;
}
