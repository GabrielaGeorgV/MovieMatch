// ВРЕМЕННО. Администрация на филми и жанрове (FR-40, FR-44) в паметта, докато Член 3 не качи своите услуги.
// Проверява истинската роля Admin на Член 5.
// Промените НЕ стигат до базата, затова не се виждат в каталога.

using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;

namespace MovieMatch.Web.Temporary;

internal sealed class SampleAdminService(AuthenticationStateProvider authenticationStateProvider, SampleStore store)
    : IAdminMovieService, IAdminLookupService, IGenreService
{
    private const int MaxTitleLength = 200;
    private const int MaxDescriptionLength = 4000; // не е уточнено в документите — наше предложение
    private const int MaxGenreNameLength = 50;

    private static readonly StringComparer BulgarianComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("bg-BG"), ignoreCase: true);

    // =====================================================================
    // Списък с филми и един филм
    // =====================================================================

    public async Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(
        MovieSearchQuery query, CancellationToken ct = default)
    {
        await Task.Delay(150, ct); // за да се вижда „Зареждане…“, както с истинска база

        lock (store.Sync)
        {
            IEnumerable<SampleMovie> movies = store.Movies;

            if (!string.IsNullOrWhiteSpace(query.Title))
                movies = movies.Where(m => m.Title.Contains(query.Title.Trim(), StringComparison.CurrentCultureIgnoreCase));

            var sorted = movies
                .OrderBy(m => m.Title, BulgarianComparer)
                .ThenBy(m => m.Id)
                .ToList();

            int page = Math.Max(1, query.Page);
            var items = sorted
                .Skip((page - 1) * MovieSearchQuery.PageSize)
                .Take(MovieSearchQuery.PageSize)
                .Select(ToCard)
                .ToList();

            return Result<PagedResult<MovieCardViewModel>>.Success(
                new PagedResult<MovieCardViewModel>(items, sorted.Count, page, MovieSearchQuery.PageSize));
        }
    }

    public async Task<Result<AdminMovieViewModel>> GetMovieAsync(int movieId, CancellationToken ct = default)
    {
        await Task.Delay(100, ct);

        lock (store.Sync)
        {
            var movie = store.Movies.FirstOrDefault(m => m.Id == movieId);
            return movie is null
                ? Result<AdminMovieViewModel>.NotFound("Филмът не е намерен.")
                : Result<AdminMovieViewModel>.Success(ToAdminMovie(movie));
        }
    }

    // =====================================================================
    // Добавяне, редакция и изтриване на филм
    // =====================================================================

    async Task<Result<AdminMovieViewModel>> IAdminMovieService.CreateAsync(CreateMovieDto dto, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (!await IsAdminAsync())
            return Result<AdminMovieViewModel>.Forbidden(NotAdminMessage);

        lock (store.Sync)
        {
            var errors = ValidateMovie(dto.Title, dto.ReleaseYear, dto.Duration, dto.Description,
                                       dto.PosterUrl, dto.GenreIds, dto.LanguageIds);
            if (errors.Count > 0)
                return Result<AdminMovieViewModel>.Validation("Проверете полетата.", errors);

            var movie = new SampleMovie(
                store.NextMovieId(),
                dto.Title.Trim(),
                dto.ReleaseYear,
                dto.Duration,
                dto.GenreIds.Distinct().ToArray(),
                dto.LanguageIds.Distinct().ToArray(),
                AverageRating: null,
                Description: Clean(dto.Description),
                PosterUrl: Clean(dto.PosterUrl));

            store.Movies.Add(movie);
            return Result<AdminMovieViewModel>.Success(ToAdminMovie(movie));
        }
    }

    async Task<Result<AdminMovieViewModel>> IAdminMovieService.UpdateAsync(int id, UpdateMovieDto dto, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (!await IsAdminAsync())
            return Result<AdminMovieViewModel>.Forbidden(NotAdminMessage);

        lock (store.Sync)
        {
            int index = store.Movies.FindIndex(m => m.Id == id);
            if (index < 0)
                return Result<AdminMovieViewModel>.NotFound("Филмът не е намерен. Може би е изтрит.");

            var errors = ValidateMovie(dto.Title, dto.ReleaseYear, dto.Duration, dto.Description,
                                       dto.PosterUrl, dto.GenreIds, dto.LanguageIds);
            if (errors.Count > 0)
                return Result<AdminMovieViewModel>.Validation("Проверете полетата.", errors);

            // Id, TMDB номерът и измислената средна оценка не се променят.
            store.Movies[index] = store.Movies[index] with
            {
                Title = dto.Title.Trim(),
                ReleaseYear = dto.ReleaseYear,
                Duration = dto.Duration,
                GenreIds = dto.GenreIds.Distinct().ToArray(),
                LanguageIds = dto.LanguageIds.Distinct().ToArray(),
                Description = Clean(dto.Description),
                PosterUrl = Clean(dto.PosterUrl)
            };

            return Result<AdminMovieViewModel>.Success(ToAdminMovie(store.Movies[index]));
        }
    }

    async Task<Result<bool>> IAdminMovieService.DeleteAsync(int id, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (!await IsAdminAsync())
            return Result<bool>.Forbidden(NotAdminMessage);

        lock (store.Sync)
        {
            return store.Movies.RemoveAll(m => m.Id == id) > 0
                ? Result<bool>.Success(true)
                : Result<bool>.NotFound("Филмът не е намерен. Може би вече е изтрит.");
        }
    }

    /// <summary>Проверка на полетата на филм (FR-44). Ключовете съвпадат с имената на полетата във формата.</summary>
    private Dictionary<string, string> ValidateMovie(
        string? title, int year, int duration, string? description, string? posterUrl,
        IReadOnlyList<int>? genreIds, IReadOnlyList<int>? languageIds)
    {
        var errors = new Dictionary<string, string>();
        int maxYear = DateTime.Today.Year + 2;
        string cleanTitle = (title ?? "").Trim();

        if (cleanTitle.Length == 0)
            errors["Title"] = "Заглавието е задължително.";
        else if (cleanTitle.Length > MaxTitleLength)
            errors["Title"] = $"Заглавието може да е до {MaxTitleLength} символа.";

        if (year < 1888 || year > maxYear)
            errors["ReleaseYear"] = $"Годината трябва да е между 1888 и {maxYear}.";

        if (duration is < 1 or > 600)
            errors["Duration"] = "Продължителността трябва да е между 1 и 600 минути.";

        if ((description ?? "").Trim().Length > MaxDescriptionLength)
            errors["Description"] = $"Описанието може да е до {MaxDescriptionLength} символа.";

        if (!string.IsNullOrWhiteSpace(posterUrl) &&
            !(Uri.TryCreate(posterUrl.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps))
            errors["PosterUrl"] = "Постерът трябва да е пълен адрес, който започва с https://";

        if (genreIds is null || genreIds.Count == 0)
            errors["GenreIds"] = "Изберете поне един жанр.";
        else if (genreIds.Any(id => store.Genres.All(g => g.Id != id)))
            errors["GenreIds"] = "Избран е непознат жанр.";

        if (languageIds is null || languageIds.Count == 0)
            errors["LanguageIds"] = "Изберете поне един език.";
        else if (languageIds.Any(id => SampleData.Languages.All(l => l.Id != id)))
            errors["LanguageIds"] = "Избран е непознат език.";

        return errors;
    }

    // =====================================================================
    // Жанрове
    // =====================================================================

    public async Task<Result<IReadOnlyList<GenreViewModel>>> GetAllAsync(CancellationToken ct = default)
    {
        await Task.Delay(100, ct);

        lock (store.Sync)
        {
            IReadOnlyList<GenreViewModel> list = store.Genres
                .OrderBy(g => g.Name, BulgarianComparer)
                .Select(ToGenreViewModel)
                .ToList();
            return Result<IReadOnlyList<GenreViewModel>>.Success(list);
        }
    }

    async Task<Result<GenreViewModel>> IGenreService.CreateAsync(string name, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (!await IsAdminAsync())
            return Result<GenreViewModel>.Forbidden(NotAdminMessage);

        lock (store.Sync)
        {
            if (ValidateGenreName(name, exceptId: null) is string error)
                return Result<GenreViewModel>.Invalid("Name", error);

            var genre = new LookupItem(store.NextGenreId(), name.Trim());
            store.Genres.Add(genre);
            return Result<GenreViewModel>.Success(ToGenreViewModel(genre));
        }
    }

    async Task<Result<GenreViewModel>> IGenreService.UpdateAsync(int id, string name, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (!await IsAdminAsync())
            return Result<GenreViewModel>.Forbidden(NotAdminMessage);

        lock (store.Sync)
        {
            int index = store.Genres.FindIndex(g => g.Id == id);
            if (index < 0)
                return Result<GenreViewModel>.NotFound("Жанрът не е намерен. Може би е изтрит.");

            if (ValidateGenreName(name, exceptId: id) is string error)
                return Result<GenreViewModel>.Invalid("Name", error);

            store.Genres[index] = new LookupItem(id, name.Trim());
            return Result<GenreViewModel>.Success(ToGenreViewModel(store.Genres[index]));
        }
    }

    async Task<Result<bool>> IGenreService.DeleteAsync(int id, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (!await IsAdminAsync())
            return Result<bool>.Forbidden(NotAdminMessage);

        lock (store.Sync)
        {
            var genre = store.Genres.FirstOrDefault(g => g.Id == id);
            if (genre is null)
                return Result<bool>.NotFound("Жанрът не е намерен. Може би вече е изтрит.");

            // Не позволяваме филм да остане без жанр (т. 4.1 от архитектурата).
            var onlyThisGenre = store.Movies.Where(m => m.GenreIds.Length == 1 && m.GenreIds[0] == id).ToList();
            if (onlyThisGenre.Count > 0)
            {
                string titles = string.Join(", ", onlyThisGenre.Take(3).Select(m => $"„{m.Title}“"));
                string more = onlyThisGenre.Count > 3 ? $" и още {onlyThisGenre.Count - 3}" : "";
                return Result<bool>.Conflict(
                    $"„{genre.Name}“ не може да се изтрие, защото е единственият жанр на {titles}{more}. " +
                    "Първо добавете друг жанр на тези филми.");
            }

            // Махаме връзките с филмите (FR-40).
            for (int i = 0; i < store.Movies.Count; i++)
            {
                if (store.Movies[i].GenreIds.Contains(id))
                    store.Movies[i] = store.Movies[i] with { GenreIds = store.Movies[i].GenreIds.Where(g => g != id).ToArray() };
            }

            store.Genres.Remove(genre);
            return Result<bool>.Success(true);
        }
    }

    /// <summary>Връща текст на грешката или null, ако името е наред. Викай вътре в lock.</summary>
    private string? ValidateGenreName(string? name, int? exceptId)
    {
        string clean = (name ?? "").Trim();

        if (clean.Length == 0)
            return "Името на жанра е задължително.";
        if (clean.Length > MaxGenreNameLength)
            return $"Името може да е до {MaxGenreNameLength} символа.";
        if (store.Genres.Any(g => g.Id != exceptId && string.Equals(g.Name, clean, StringComparison.CurrentCultureIgnoreCase)))
            return "Вече има жанр с това име.";

        return null;
    }

    // =====================================================================
    // Жанрове и езици за отметките във формите
    // =====================================================================

    public Task<IReadOnlyList<LookupItem>> GetGenresAsync(CancellationToken ct = default)
    {
        lock (store.Sync)
        {
            // Копие, подредено по име, за да не се промени, докато страницата го ползва.
            IReadOnlyList<LookupItem> snapshot = store.Genres.OrderBy(g => g.Name, BulgarianComparer).ToList();
            return Task.FromResult(snapshot);
        }
    }

    public Task<IReadOnlyList<LookupItem>> GetLanguagesAsync(CancellationToken ct = default) =>
        Task.FromResult(SampleData.Languages);

    // =====================================================================
    // Помощни (викай ги вътре в lock (store.Sync))
    // =====================================================================

    private MovieCardViewModel ToCard(SampleMovie movie) => new(
        movie.Id,
        movie.Title,
        movie.ReleaseYear,
        movie.Duration,
        movie.GenreIds.Select(GenreName).ToList(),
        movie.PosterUrl,
        movie.AverageRating);

    private static AdminMovieViewModel ToAdminMovie(SampleMovie movie) => new(
        movie.Id,
        movie.Title,
        movie.ReleaseYear,
        movie.Duration,
        movie.Description,
        movie.PosterUrl,
        movie.TmdbId,
        movie.GenreIds.ToList(),
        movie.LanguageIds.ToList());

    private GenreViewModel ToGenreViewModel(LookupItem genre) =>
        new(genre.Id, genre.Name, store.Movies.Count(m => m.GenreIds.Contains(genre.Id)));

    private string GenreName(int id) =>
        store.Genres.FirstOrDefault(g => g.Id == id)?.Name ?? "?";

    private static string? Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private const string NotAdminMessage = "Само администратор може да прави това.";

    /// <summary>Влязъл ли е потребителят и има ли истинската роля Admin (на Член 5).</summary>
    private async Task<bool> IsAdminAsync()
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated == true && user.IsInRole("Admin");
    }
}
