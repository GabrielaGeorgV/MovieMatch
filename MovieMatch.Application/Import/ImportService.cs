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
    public Task<Result<ImportResultViewModel>> ConfirmAsync(
        ImportMovieDto dto,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Ще бъде добавено в следващата стъпка.");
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