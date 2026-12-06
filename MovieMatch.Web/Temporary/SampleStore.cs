// ВРЕМЕННО „хранилище“ в паметта САМО за администрацията (филми, жанрове, администратори).
// Помни промените, докато сайтът работи. При рестарт (F5 във Visual Studio) всичко се връща в началното положение.
// Каталогът и личните данни на потребителите вече са в истинската база (услугите на Член 1).

namespace MovieMatch.Web.Temporary;

internal sealed class SampleStore
{
    // Само една нишка може да чете или пише в даден момент. Всичко по-долу се ползва вътре в lock (Sync).
    public object Sync { get; } = new();

    /// <summary>Филмите в администрацията. Тя добавя, променя и трие филми тук.</summary>
    public List<SampleMovie> Movies { get; }

    /// <summary>Жанровете в администрацията. Тя ги добавя, преименува и трие.</summary>
    public List<LookupItem> Genres { get; }

    /// <summary>Id-тата на администраторите (временно, докато ролите на Член 5 не са в master).</summary>
    public HashSet<string> AdminUserIds { get; } = new();

    private int nextMovieId;
    private int nextGenreId;

    public SampleStore()
    {
        // Начално състояние от SampleData, заедно с описанията и TMDB номерата.
        Movies = SampleData.Movies
            .Select(m => m with
            {
                Description = SampleData.Descriptions.GetValueOrDefault(m.Id),
                TmdbId = SampleData.TmdbIds.TryGetValue(m.Id, out var tmdbId) ? tmdbId : null
            })
            .ToList();
        Genres = SampleData.Genres.ToList();

        nextMovieId = Movies.Max(m => m.Id);
        nextGenreId = Genres.Max(g => g.Id);
    }

    public int NextMovieId() => ++nextMovieId;
    public int NextGenreId() => ++nextGenreId;
}
