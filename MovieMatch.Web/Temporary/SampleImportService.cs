// ВРЕМЕННО. Имитира импорт от TMDB, без да вика истинския TMDB (FR-41–FR-43).
// Истинският клиент към TMDB го прави Член 3. Тук „TMDB“ е малък списък с примерни филми.
//
// За проба:
//   • „боен“, „форест“, „аферим“      → нови филми
//   • „шоушенк“, „кръстник“, tt0133093 → вече са в каталога (проверка за дубликат, FR-42)
//   • „аферим“                         → липсва продължителност и има нови жанрове
//   • „грешка“                         → TMDB „не отговаря“ (FR-43)

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components.Authorization;

namespace MovieMatch.Web.Temporary;

internal sealed partial class SampleImportService(
    AuthenticationStateProvider authenticationStateProvider,
    SampleStore store) : IImportService
{
    /// <summary>Един филм в „TMDB“. null = TMDB няма тази информация.</summary>
    private sealed record FakeTmdbMovie(
        int TmdbId, string? ImdbId, string Title, int? Year, int? Runtime,
        string? Overview, string[] Genres, string[] Languages);

    // Описанията са кратки и написани от нас. Номерът 9000001 е измислен.
    private static readonly FakeTmdbMovie[] FakeTmdb =
    [
        new(550, "tt0137523", "Боен клуб", 1999, 139,
            "Офис служител, който страда от безсъние, и харизматичен продавач на сапун създават подземен боен клуб.",
            ["Драма"], ["Английски"]),
        new(13, "tt0109830", "Форест Гъмп", 1994, 142,
            "Простодушен, но добър човек преминава през няколко десетилетия от американската история.",
            ["Комедия", "Драма", "Романтика"], ["Английски"]),
        new(9000001, null, "Аферим!", 2015, null,
            "Полицай и синът му търсят избягал роб из Влашко през XIX век.",
            ["Драма", "Уестърн", "Исторически"], ["Румънски"]),
        new(278, "tt0111161", "Изкуплението Шоушенк", 1994, 142, null,
            ["Драма", "Криминален"], ["Английски"]),
        new(238, "tt0068646", "Кръстникът", 1972, 175, null,
            ["Драма", "Криминален"], ["Английски", "Италиански"]),
        new(603, "tt0133093", "Матрицата", 1999, 136, null,
            ["Екшън", "Фантастика"], ["Английски"])
    ];

    [GeneratedRegex(@"^tt\d{7,10}$", RegexOptions.IgnoreCase)]
    private static partial Regex ImdbIdPattern();

    public async Task<Result<IReadOnlyList<ImportSearchItemViewModel>>> SearchAsync(string term, CancellationToken ct = default)
    {
        await Task.Delay(600, ct); // като истинска заявка по интернет

        if (!await IsSignedInAsync())
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.Unauthenticated();

        string clean = (term ?? "").Trim();
        if (clean.Length == 0)
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.Invalid("Term", "Въведете заглавие или IMDb ID.");
        if (clean.Length > 200)
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.Invalid("Term", "Търсенето може да е до 200 символа.");

        // Симулирана грешка на външната услуга (FR-43).
        if (clean.Equals("грешка", StringComparison.CurrentCultureIgnoreCase) || clean.Equals("error", StringComparison.OrdinalIgnoreCase))
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.ExternalUnavailable(
                "TMDB не отговаря в момента. Опитайте отново след малко. Останалата част от сайта работи нормално.");

        IEnumerable<FakeTmdbMovie> found;
        if (ImdbIdPattern().IsMatch(clean))
            found = FakeTmdb.Where(m => string.Equals(m.ImdbId, clean, StringComparison.OrdinalIgnoreCase));
        else if (int.TryParse(clean, out int tmdbId))
            found = FakeTmdb.Where(m => m.TmdbId == tmdbId);
        else
            found = FakeTmdb.Where(m => m.Title.Contains(clean, StringComparison.CurrentCultureIgnoreCase));

        lock (store.Sync)
        {
            IReadOnlyList<ImportSearchItemViewModel> items = found
                .Take(10)
                .Select(m => new ImportSearchItemViewModel(m.TmdbId, m.Title, m.Year, PosterUrl: null, ExistingId(m.TmdbId, m.ImdbId)))
                .ToList();
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.Success(items);
        }
    }

    public async Task<Result<ImportPreviewViewModel>> PreviewAsync(int tmdbId, CancellationToken ct = default)
    {
        await Task.Delay(600, ct);

        if (!await IsSignedInAsync())
            return Result<ImportPreviewViewModel>.Unauthenticated();

        var movie = FakeTmdb.FirstOrDefault(m => m.TmdbId == tmdbId);
        if (movie is null)
            return Result<ImportPreviewViewModel>.NotFound("TMDB няма филм с този номер.");

        // Езиците от TMDB, които ги има в нашия списък. Другите администраторът избира сам.
        var languageIds = SampleData.Languages
            .Where(l => movie.Languages.Contains(l.Name, StringComparer.CurrentCultureIgnoreCase))
            .Select(l => l.Id)
            .ToList();

        lock (store.Sync)
        {
            return Result<ImportPreviewViewModel>.Success(new ImportPreviewViewModel(
                movie.TmdbId, movie.ImdbId, movie.Title, movie.Year, movie.Runtime, movie.Overview,
                PosterUrl: null, movie.Genres, languageIds, ExistingId(movie.TmdbId, movie.ImdbId)));
        }
    }

    public async Task<Result<ImportResultViewModel>> ConfirmAsync(ImportMovieDto dto, CancellationToken ct = default)
    {
        await Task.Delay(300, ct);

        if (!await IsSignedInAsync())
            return Result<ImportResultViewModel>.Unauthenticated();

        var errors = Validate(dto);
        if (errors.Count > 0)
            return Result<ImportResultViewModel>.Validation("Проверете полетата.", errors);

        // Всичко става наведнъж в lock: или се записва и филмът, и новите жанрове, или нищо (FR-43).
        lock (store.Sync)
        {
            // Повторен импорт: показваме съществуващия филм, без да създаваме нов (FR-42).
            if (ExistingId(dto.TmdbId, dto.ImdbId) is int existingId)
                return Result<ImportResultViewModel>.Success(new ImportResultViewModel(existingId, Created: false));

            var genreIds = new List<int>();
            foreach (string name in dto.GenreNames.Select(n => n.Trim()).Distinct(StringComparer.CurrentCultureIgnoreCase))
            {
                var genre = store.Genres.FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.CurrentCultureIgnoreCase));
                if (genre is null)
                {
                    genre = new LookupItem(store.NextGenreId(), name);
                    store.Genres.Add(genre); // нов жанр — едва сега, при потвърждението
                }
                genreIds.Add(genre.Id);
            }

            int movieId = store.NextMovieId();
            store.Movies.Add(new SampleMovie(
                movieId,
                dto.Title.Trim(),
                dto.ReleaseYear,
                dto.Duration,
                genreIds.ToArray(),
                dto.LanguageIds.Distinct().ToArray(),
                AverageRating: null,
                Description: string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                PosterUrl: string.IsNullOrWhiteSpace(dto.PosterUrl) ? null : dto.PosterUrl.Trim(),
                ImdbId: string.IsNullOrWhiteSpace(dto.ImdbId) ? null : dto.ImdbId.Trim(),
                TmdbId: dto.TmdbId));

            return Result<ImportResultViewModel>.Success(new ImportResultViewModel(movieId, Created: true));
        }
    }

    // ===== Помощни =====

    private Dictionary<string, string> Validate(ImportMovieDto dto)
    {
        var errors = new Dictionary<string, string>();
        int maxYear = DateTime.Today.Year + 2;
        string title = (dto.Title ?? "").Trim();

        if (title.Length == 0)
            errors["Title"] = "Заглавието е задължително.";
        else if (title.Length > 200)
            errors["Title"] = "Заглавието може да е до 200 символа.";

        if (dto.ReleaseYear < 1888 || dto.ReleaseYear > maxYear)
            errors["ReleaseYear"] = $"Годината трябва да е между 1888 и {maxYear}.";

        if (dto.Duration is < 1 or > 600)
            errors["Duration"] = "Продължителността трябва да е между 1 и 600 минути.";

        if (!string.IsNullOrWhiteSpace(dto.ImdbId) && !ImdbIdPattern().IsMatch(dto.ImdbId.Trim()))
            errors["ImdbId"] = "IMDb ID трябва да е във вида tt1234567.";

        var genreNames = (dto.GenreNames ?? Array.Empty<string>()).Select(n => (n ?? "").Trim()).ToList();
        if (genreNames.Count == 0)
            errors["GenreNames"] = "Изберете поне един жанр.";
        else if (genreNames.Any(n => n.Length == 0 || n.Length > 50))
            errors["GenreNames"] = "Името на жанр трябва да е от 1 до 50 символа.";

        if (dto.LanguageIds is null || dto.LanguageIds.Count == 0)
            errors["LanguageIds"] = "Изберете поне един език.";
        else if (dto.LanguageIds.Any(id => SampleData.Languages.All(l => l.Id != id)))
            errors["LanguageIds"] = "Избран е непознат език.";

        if (!string.IsNullOrWhiteSpace(dto.PosterUrl) &&
            !(Uri.TryCreate(dto.PosterUrl.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps))
            errors["PosterUrl"] = "Постерът трябва да е пълен адрес, който започва с https://";

        return errors;
    }

    /// <summary>Номерът на нашия филм със същия TMDB или IMDb ID, ако има. Викай вътре в lock.</summary>
    private int? ExistingId(int tmdbId, string? imdbId) =>
        store.Movies.FirstOrDefault(m =>
            m.TmdbId == tmdbId ||
            (imdbId is not null && string.Equals(m.ImdbId, imdbId, StringComparison.OrdinalIgnoreCase)))?.Id;

    private async Task<bool> IsSignedInAsync() =>
        (await authenticationStateProvider.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated == true;
}
