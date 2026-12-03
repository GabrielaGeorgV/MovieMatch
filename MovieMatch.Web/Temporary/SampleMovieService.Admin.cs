// ВРЕМЕННО. Администрация на филми и жанрове (FR-40, FR-44) в паметта.
// ВНИМАНИЕ: тук НЕ се проверява дали потребителят е администратор, защото ролите още ги няма.
// Истинските услуги на Член 1 ще викат RequireAdminAsync (т. 4.1.4 от архитектурата).

namespace MovieMatch.Web.Temporary;

internal sealed partial class SampleMovieService : IGenreService
{
    private const int MaxTitleLength = 200;
    private const int MaxDescriptionLength = 4000; // не е уточнено в документите — наше предложение
    private const int MaxGenreNameLength = 50;

    // =====================================================================
    // Филми
    // =====================================================================

    async Task<Result<MovieDetailsViewModel>> IMovieService.CreateAsync(CreateMovieDto dto, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (await CurrentUserNameAsync() is null)
            return Result<MovieDetailsViewModel>.Unauthenticated();

        int newId;
        lock (store.Sync)
        {
            var errors = ValidateMovie(dto.Title, dto.ReleaseYear, dto.Duration, dto.Description,
                                       dto.PosterUrl, dto.GenreIds, dto.LanguageIds);
            if (errors.Count > 0)
                return Result<MovieDetailsViewModel>.Validation("Проверете полетата.", errors);

            newId = store.NextMovieId();
            store.Movies.Add(new SampleMovie(
                newId,
                dto.Title.Trim(),
                dto.ReleaseYear,
                dto.Duration,
                dto.GenreIds.Distinct().ToArray(),
                dto.LanguageIds.Distinct().ToArray(),
                AverageRating: null,
                Description: Clean(dto.Description),
                PosterUrl: Clean(dto.PosterUrl)));
        }

        return await GetMovieAsync(newId, ct);
    }

    async Task<Result<MovieDetailsViewModel>> IMovieService.UpdateAsync(int id, UpdateMovieDto dto, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (await CurrentUserNameAsync() is null)
            return Result<MovieDetailsViewModel>.Unauthenticated();

        lock (store.Sync)
        {
            int index = store.Movies.FindIndex(m => m.Id == id);
            if (index < 0)
                return Result<MovieDetailsViewModel>.NotFound("Филмът не е намерен. Може би е изтрит.");

            var errors = ValidateMovie(dto.Title, dto.ReleaseYear, dto.Duration, dto.Description,
                                       dto.PosterUrl, dto.GenreIds, dto.LanguageIds);
            if (errors.Count > 0)
                return Result<MovieDetailsViewModel>.Validation("Проверете полетата.", errors);

            // Id, IMDb ID и измислените „чужди“ оценки не се променят.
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
        }

        return await GetMovieAsync(id, ct);
    }

    async Task<Result<bool>> IMovieService.DeleteAsync(int id, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (await CurrentUserNameAsync() is null)
            return Result<bool>.Unauthenticated();

        lock (store.Sync)
        {
            int removed = store.Movies.RemoveAll(m => m.Id == id);
            if (removed == 0)
                return Result<bool>.NotFound("Филмът не е намерен. Може би вече е изтрит.");

            // Заедно с филма се махат оценките, ревютата и записите в списъци (FR-40).
            foreach (var (_, data) in store.AllUsers)
            {
                data.Ratings.Remove(id);
                data.Reviews.Remove(id);
                data.Lists.Remove(id);
            }

            return Result<bool>.Success(true);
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

    private static string? Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // =====================================================================
    // Жанрове
    // =====================================================================

    public async Task<Result<IReadOnlyList<GenreViewModel>>> GetAllAsync(CancellationToken ct = default)
    {
        await Task.Delay(100, ct);

        lock (store.Sync)
        {
            IReadOnlyList<GenreViewModel> list = store.Genres
                .OrderBy(g => g.Name, BulgarianTitleComparer)
                .Select(ToGenreViewModel)
                .ToList();
            return Result<IReadOnlyList<GenreViewModel>>.Success(list);
        }
    }

    async Task<Result<GenreViewModel>> IGenreService.CreateAsync(string name, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        if (await CurrentUserNameAsync() is null)
            return Result<GenreViewModel>.Unauthenticated();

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
        if (await CurrentUserNameAsync() is null)
            return Result<GenreViewModel>.Unauthenticated();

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
        if (await CurrentUserNameAsync() is null)
            return Result<bool>.Unauthenticated();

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

            // Махаме връзките с филми и с любимите жанрове на потребителите (FR-40).
            for (int i = 0; i < store.Movies.Count; i++)
            {
                if (store.Movies[i].GenreIds.Contains(id))
                    store.Movies[i] = store.Movies[i] with { GenreIds = store.Movies[i].GenreIds.Where(g => g != id).ToArray() };
            }
            foreach (var (_, data) in store.AllUsers)
                data.PreferredGenres.Remove(id);

            store.Genres.Remove(genre);
            return Result<bool>.Success(true);
        }
    }

    /// <summary>Връща текст на грешката или null, ако името е наред.</summary>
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

    private GenreViewModel ToGenreViewModel(LookupItem genre) =>
        new(genre.Id, genre.Name, store.Movies.Count(m => m.GenreIds.Contains(genre.Id)));
}
