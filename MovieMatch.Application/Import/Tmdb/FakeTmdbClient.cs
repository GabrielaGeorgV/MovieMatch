using MovieMatch.Application.Common;

namespace MovieMatch.Application.Import.Tmdb;

public sealed class FakeTmdbClient : ITmdbClient
{
    public const string UnavailableTrigger = "грешка";
    public const string InvalidResponseTrigger = "невалиден";
    public const int InvalidResponseMovieId = 9000002;

    private static readonly ExternalMovieData[] Movies =
    [
        new(550, "Боен клуб", 1999, 139,
            "Офис служител, който страда от безсъние, и харизматичен продавач на сапун създават подземен боен клуб.",
            null, ["Драма"], ["en"]),
        new(13, "Форест Гъмп", 1994, 142,
            "Простодушен, но добър човек преминава през няколко десетилетия от американската история.",
            null, ["Комедия", "Драма", "Романс"], ["en"]),
        new(9000001, "Аферим!", 2015, null,
            "Полицай и синът му търсят избягал роб из Влашко през XIX век.",
            null, ["Драма", "Уестърн", "Исторически"], ["ro"]),
        new(278, "Изкуплението Шоушенк", 1994, 142, null,
            null, ["Драма", "Криминален"], ["en"]),
        new(238, "Кръстникът", 1972, 175, null,
            null, ["Драма", "Криминален"], ["en", "it"]),
        new(603, "Матрицата", 1999, 136, null,
            null, ["Екшън", "Научна-фантастика"], ["en"])
    ];

    public Task<Result<IReadOnlyList<ExternalMovieSummary>>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var clean = (query ?? string.Empty).Trim();

        if (clean.Equals(UnavailableTrigger, StringComparison.CurrentCultureIgnoreCase))
        {
            return Task.FromResult(Result<IReadOnlyList<ExternalMovieSummary>>.ExternalUnavailable(
                "TMDB не отговаря в момента. Опитайте отново след малко."));
        }

        if (clean.Equals(InvalidResponseTrigger, StringComparison.CurrentCultureIgnoreCase))
        {
            return Task.FromResult(Result<IReadOnlyList<ExternalMovieSummary>>.InvalidExternalResponse(
                "TMDB върна отговор, който не може да бъде прочетен."));
        }

        IReadOnlyList<ExternalMovieSummary> found = Movies
            .Where(movie => movie.Title!.Contains(clean, StringComparison.CurrentCultureIgnoreCase))
            .Select(movie => new ExternalMovieSummary(
                movie.TmdbId,
                movie.Title!,
                movie.ReleaseYear,
                movie.PosterUrl))
            .ToList();

        return Task.FromResult(Result<IReadOnlyList<ExternalMovieSummary>>.Success(found));
    }

    public Task<Result<ExternalMovieData>> GetMovieAsync(
        int tmdbId,
        CancellationToken cancellationToken = default)
    {
        if (tmdbId == InvalidResponseMovieId)
        {
            return Task.FromResult(Result<ExternalMovieData>.InvalidExternalResponse(
                "TMDB върна отговор, който не може да бъде прочетен."));
        }

        var movie = Movies.FirstOrDefault(movie => movie.TmdbId == tmdbId);

        return Task.FromResult(movie is null
            ? Result<ExternalMovieData>.NotFound("TMDB няма филм с този номер.")
            : Result<ExternalMovieData>.Success(movie));
    }
}