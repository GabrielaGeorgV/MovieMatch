using System.Data;
using MovieMatch.Data.Entities;
using MovieMatch.Application.Common;
using MovieMatch.Application.Import.Tmdb;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data.Repositories;
using MovieMatch.Data.Seed;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Import;

public sealed class ImportService(
    ITmdbClient tmdbClient,
    IDataSessionFactory sessionFactory,
    IAccessGuard accessGuard) : IImportService
{
    private const int MaxTermLength = 200;
    private const string AdminRequired = "Само администратор може да импортира филми.";
    private const string EmptyTerm = "Въведете заглавие или TMDB номер.";
    private const string CheckFields = "Проверете отбелязаните полета.";
    private const int MinReleaseYear = 1888;
    private const int MaxYearsAhead = 5;
    private const int MaxTitleLength = 200;
    private const int MaxDuration = 600;
    private const int MaxGenreNameLength = 50;
    private const int MaxPosterUrlLength = 2048;

    // ---------- 1. ТЪРСЕНЕ ----------
    public async Task<Result<IReadOnlyList<ImportSearchItemViewModel>>> SearchAsync(
        string term,
        CancellationToken cancellationToken = default)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.Forbidden(AdminRequired);
        }

        var trimmed = (term ?? string.Empty).Trim();

        if (trimmed.Length == 0)
        {
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.ValidationError(
                EmptyTerm,
                FieldError("Term", EmptyTerm));
        }

        if (trimmed.Length > MaxTermLength)
        {
            var tooLong = $"Търсеният текст може да е най-много {MaxTermLength} символа.";
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.ValidationError(
                tooLong,
                FieldError("Term", tooLong));
        }

        var found = await FindSummariesAsync(trimmed, cancellationToken);
        if (!found.IsSuccess)
        {
            return Fail<IReadOnlyList<ImportSearchItemViewModel>, IReadOnlyList<ExternalMovieSummary>>(found);
        }

        var summaries = found.Value ?? [];
        if (summaries.Count == 0)
        {
            return Result<IReadOnlyList<ImportSearchItemViewModel>>.Success([]);
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var existing = await session.Imports.FindMovieIdsByTmdbIdsAsync(
            summaries.Select(summary => summary.TmdbId).ToArray(),
            cancellationToken);

        var items = summaries
            .Select(summary => new ImportSearchItemViewModel(
                summary.TmdbId,
                summary.Title,
                summary.ReleaseYear,
                summary.PosterUrl,
                FindExisting(existing, summary.TmdbId)))
            .ToArray();

        return Result<IReadOnlyList<ImportSearchItemViewModel>>.Success(items);
    }

    // ---------- 2. ПРЕГЛЕД ----------
    public async Task<Result<ImportPreviewViewModel>> PreviewAsync(
        int tmdbId,
        CancellationToken cancellationToken = default)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<ImportPreviewViewModel>.Forbidden(AdminRequired);
        }

        if (tmdbId <= 0)
        {
            return Result<ImportPreviewViewModel>.ValidationError(
                "TMDB номерът трябва да е положително число.");
        }

        var loaded = await tmdbClient.GetMovieAsync(tmdbId, cancellationToken);
        if (!loaded.IsSuccess || loaded.Value is null)
        {
            return Fail<ImportPreviewViewModel, ExternalMovieData>(loaded);
        }

        var movie = loaded.Value;

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var existing = await session.Imports.FindMovieIdsByTmdbIdsAsync([tmdbId], cancellationToken);
        var languages = await session.CatalogLookups.GetLanguagesAsync(cancellationToken);

        var preview = new ImportPreviewViewModel(
            movie.TmdbId,
            movie.Title,
            movie.ReleaseYear,
            movie.Duration,
            movie.Description,
            movie.PosterUrl,
            movie.GenreNames,
            MapLanguageCodes(movie.LanguageCodes, languages),
            FindExisting(existing, movie.TmdbId));

        return Result<ImportPreviewViewModel>.Success(preview);
    }

    // ---------- 3. ПОТВЪРЖДЕНИЕ (стъпка 8) ----------
    public async Task<Result<ImportResultViewModel>> ConfirmAsync(
        ImportMovieDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<ImportResultViewModel>.Forbidden(AdminRequired);
        }

        if (dto is null)
        {
            return Result<ImportResultViewModel>.ValidationError("Липсват данни за филма.");
        }

        if (dto.TmdbId <= 0)
        {
            return Result<ImportResultViewModel>.ValidationError(
                "TMDB номерът трябва да е положително число.");
        }

        var title = (dto.Title ?? string.Empty).Trim();
        var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        var posterUrl = string.IsNullOrWhiteSpace(dto.PosterUrl) ? null : dto.PosterUrl.Trim();

        var genreNames = (dto.GenreNames ?? [])
            .Select(name => (name ?? string.Empty).Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var languageIds = (dto.LanguageIds ?? [])
            .Distinct()
            .ToList();

        var errors = ValidateMovie(title, dto.ReleaseYear, dto.Duration, genreNames, languageIds, posterUrl);
        if (errors.Count > 0)
        {
            return Result<ImportResultViewModel>.ValidationError(CheckFields, errors);
        }

        try
        {
            await using var session = await sessionFactory.CreateAsync(cancellationToken);

            return await session.ExecuteInTransactionAsync(
                IsolationLevel.Serializable,
                async token =>
                {
                    var existing = await session.Imports.FindMovieIdsByTmdbIdsAsync([dto.TmdbId], token);
                    if (existing.TryGetValue(dto.TmdbId, out var existingMovieId))
                    {
                        return Result<ImportResultViewModel>.Success(
                            new ImportResultViewModel(existingMovieId, false));
                    }

                    var languages = await session.CatalogLookups.GetLanguagesAsync(token);
                    if (languageIds.Any(id => !languages.Any(language => language.Id == id)))
                    {
                        return Result<ImportResultViewModel>.ValidationError(
                            CheckFields,
                            FieldError("LanguageIds", "Избран е език, който вече не съществува."));
                    }

                    var genres = await FindOrCreateGenresAsync(session, genreNames, token);

                    var movie = new Movie
                    {
                        Title = title,
                        TmdbId = dto.TmdbId,
                        ReleaseYear = dto.ReleaseYear,
                        DurationMinutes = dto.Duration,
                        Description = description,
                        PosterUrl = posterUrl
                    };

                    foreach (var genre in genres)
                    {
                        movie.MovieGenres.Add(new MovieGenre { Genre = genre });
                    }

                    foreach (var languageId in languageIds)
                    {
                        movie.MovieLanguages.Add(new MovieLanguage { LanguageId = languageId });
                    }

                    session.Imports.AddMovie(movie);
                    await session.SaveChangesAsync(token);

                    return Result<ImportResultViewModel>.Success(
                        new ImportResultViewModel(movie.Id, true));
                },
                cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            var movieId = await FindMovieIdAsync(dto.TmdbId, cancellationToken);

            return movieId is null
                ? Result<ImportResultViewModel>.Conflict(
                    "Данните бяха променени междувременно. Опитайте отново.")
                : Result<ImportResultViewModel>.Success(
                    new ImportResultViewModel(movieId.Value, false));
        }
    }

    // ---------- ПОМОЩНИ МЕТОДИ ----------
    private async Task<Result<IReadOnlyList<ExternalMovieSummary>>> FindSummariesAsync(
        string term,
        CancellationToken cancellationToken)
    {
        var results = new List<ExternalMovieSummary>();

        if (int.TryParse(term, out var tmdbId) && tmdbId > 0)
        {
            var byId = await tmdbClient.GetMovieAsync(tmdbId, cancellationToken);

            if (byId.IsSuccess && byId.Value is not null)
            {
                results.Add(ToSummary(byId.Value));
            }
            else if (byId.Code != ResultCode.NotFound)
            {
                return Fail<IReadOnlyList<ExternalMovieSummary>, ExternalMovieData>(byId);
            }
        }

        var search = await tmdbClient.SearchAsync(term, cancellationToken);
        if (!search.IsSuccess)
        {
            return search;
        }

        foreach (var summary in search.Value ?? [])
        {
            if (!results.Any(result => result.TmdbId == summary.TmdbId))
            {
                results.Add(summary);
            }
        }

        return Result<IReadOnlyList<ExternalMovieSummary>>.Success(results);
    }

    private static ExternalMovieSummary ToSummary(ExternalMovieData movie) =>
        new(movie.TmdbId, movie.Title ?? "(без заглавие)", movie.ReleaseYear, movie.PosterUrl);

    private static int? FindExisting(IReadOnlyDictionary<int, int> existing, int tmdbId) =>
        existing.TryGetValue(tmdbId, out var movieId) ? movieId : null;

    private static IReadOnlyList<int> MapLanguageCodes(
        IReadOnlyList<string> codes,
        IReadOnlyList<CatalogLookupItem> languages)
    {
        var ids = new List<int>();

        foreach (var code in codes)
        {
            if (!CatalogLanguages.NamesByCode.TryGetValue(code, out var name))
            {
                continue;
            }

            var language = languages.FirstOrDefault(
                item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

            if (language is not null && !ids.Contains(language.Id))
            {
                ids.Add(language.Id);
            }
        }

        return ids;
    }

    private static IReadOnlyDictionary<string, string> FieldError(string field, string message) =>
        new Dictionary<string, string> { [field] = message };
    private static Dictionary<string, string> ValidateMovie(
        string title,
        int releaseYear,
        int duration,
        IReadOnlyList<string> genreNames,
        IReadOnlyList<int> languageIds,
        string? posterUrl)
    {
        var errors = new Dictionary<string, string>();
        var maxYear = DateTime.UtcNow.Year + MaxYearsAhead;

        if (title.Length == 0)
        {
            errors["Title"] = "Въведете заглавие.";
        }
        else if (title.Length > MaxTitleLength)
        {
            errors["Title"] = $"Заглавието може да е най-много {MaxTitleLength} символа.";
        }

        if (releaseYear < MinReleaseYear || releaseYear > maxYear)
        {
            errors["ReleaseYear"] = $"Годината трябва да е между {MinReleaseYear} и {maxYear}.";
        }

        if (duration < 1 || duration > MaxDuration)
        {
            errors["Duration"] = $"Продължителността трябва да е между 1 и {MaxDuration} минути.";
        }

        if (genreNames.Count == 0)
        {
            errors["GenreNames"] = "Изберете поне един жанр.";
        }
        else if (genreNames.Any(name => name.Length > MaxGenreNameLength))
        {
            errors["GenreNames"] = $"Името на жанр може да е най-много {MaxGenreNameLength} символа.";
        }

        if (languageIds.Count == 0)
        {
            errors["LanguageIds"] = "Изберете поне един език.";
        }

        if (posterUrl is not null && !IsValidPosterUrl(posterUrl))
        {
            errors["PosterUrl"] = "Адресът на плаката трябва да е пълен адрес, започващ с http:// или https://.";
        }

        return errors;
    }

    private static bool IsValidPosterUrl(string url) =>
        url.Length <= MaxPosterUrlLength
        && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static async Task<IReadOnlyList<Genre>> FindOrCreateGenresAsync(
        IDataSession session,
        IReadOnlyList<string> names,
        CancellationToken cancellationToken)
    {
        var existing = await session.Imports.FindGenresByNamesAsync(names, cancellationToken);
        var genres = new List<Genre>();

        foreach (var name in names)
        {
            var genre = existing.FirstOrDefault(
                item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

            if (genre is null)
            {
                genre = new Genre { Name = name };
                session.Imports.AddGenre(genre);
            }

            genres.Add(genre);
        }

        return genres;
    }

    private async Task<int?> FindMovieIdAsync(int tmdbId, CancellationToken cancellationToken)
    {
        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var existing = await session.Imports.FindMovieIdsByTmdbIdsAsync([tmdbId], cancellationToken);
        return FindExisting(existing, tmdbId);
    }

    private static Result<TOut> Fail<TOut, TIn>(Result<TIn> failed)
    {
        var message = failed.Message ?? "TMDB върна непълни данни.";

        return failed.Code switch
        {
            ResultCode.NotFound => Result<TOut>.NotFound(message),
            ResultCode.ValidationError => Result<TOut>.ValidationError(message, failed.FieldErrors),
            ResultCode.ExternalUnavailable => Result<TOut>.ExternalUnavailable(message),
            _ => Result<TOut>.InvalidExternalResponse(message)
        };
    }
}