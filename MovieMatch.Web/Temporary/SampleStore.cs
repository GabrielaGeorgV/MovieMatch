// ВРЕМЕННО „хранилище“ в паметта. Помни оценките, ревютата и списъците на всеки потребител,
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
    // Само една нишка може да чете или пише в даден момент.
    public object Sync { get; } = new();

    private readonly Dictionary<string, UserData> users = new(StringComparer.OrdinalIgnoreCase);
    private int nextReviewId = 1000;

    public int NextReviewId() => ++nextReviewId;

    /// <summary>
    /// Данните на потребителя. Новият потребител получава няколко примерни записа,
    /// за да не е всичко празно. Викай само вътре в lock (Sync).
    /// </summary>
    public UserData For(string userName)
    {
        if (users.TryGetValue(userName, out var data))
            return data;

        data = new UserData();
        foreach (var (movieId, sample) in SampleData.MyData)
        {
            if (sample.Rating is int rating)
                data.Ratings[movieId] = rating;
            if (sample.List is ListType list)
                data.Lists[movieId] = new ListEntry(list, DateTime.Now.AddDays(-movieId), sample.WatchedAt);
        }
        foreach (var review in SampleData.Reviews.Where(r => r.IsMine))
            data.Reviews[review.MovieId] = new UserReview(review.Id, review.CreatedAt, review.UpdatedAt, review.Content);

        users[userName] = data;
        return data;
    }

    /// <summary>Всички потребители, които имат данни. Викай само вътре в lock (Sync).</summary>
    public IEnumerable<KeyValuePair<string, UserData>> AllUsers => users;
}
