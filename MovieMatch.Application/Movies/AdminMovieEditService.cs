using System.Data;
using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data.Entities;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Movies;

public sealed class AdminMovieEditService(IDataSessionFactory sessionFactory, IAccessGuard accessGuard)
    : IAdminMovieEditService
{
    private const string AdminRequired = "Само администратор може да редактира филми.";
    private const string InvalidId = "Идентификаторът на филма трябва да е положително число.";
    private const string MovieNotFound = "Филмът не е намерен.";

    public async Task<Result<MovieAdminEditViewModel>> GetMovieForAdminAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<MovieAdminEditViewModel>.Forbidden(AdminRequired);
        }

        if (movieId <= 0)
        {
            return Result<MovieAdminEditViewModel>.ValidationError(InvalidId);
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var movie = await session.Movies.FindAsync(movieId, cancellationToken);
        if (movie is null)
        {
            return Result<MovieAdminEditViewModel>.NotFound(MovieNotFound);
        }

        return Result<MovieAdminEditViewModel>.Success(new MovieAdminEditViewModel(
            movie.Id, movie.Title, movie.ReleaseYear, movie.DurationMinutes, movie.Description, movie.PosterUrl,
            movie.TmdbId, movie.MovieGenres.Select(link => link.GenreId).ToArray(),
            movie.MovieLanguages.Select(link => link.LanguageId).ToArray()));
    }

    public Task<Result<int>> CreateMovieAsync(
        MovieEditRequest request,
        CancellationToken cancellationToken = default) =>
        SaveMovieAsync(null, request, static movie => movie.Id, cancellationToken);

    public Task<Result<bool>> UpdateMovieAsync(
        int movieId,
        MovieEditRequest request,
        CancellationToken cancellationToken = default) =>
        SaveMovieAsync(movieId, request, static _ => true, cancellationToken);

    public async Task<Result<bool>> DeleteMovieAsync(int movieId, CancellationToken cancellationToken = default)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<bool>.Forbidden("Само администратор може да изтрива филми.");
        }

        if (movieId <= 0)
        {
            return Result<bool>.ValidationError(InvalidId);
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        try
        {
            // SQL Server премахва филма и свързаните записи с една каскадна операция.
            var deleted = await session.ExecuteInTransactionAsync(
                IsolationLevel.ReadCommitted,
                token => session.Movies.DeleteAsync(movieId, token),
                cancellationToken);

            return deleted ? Result<bool>.Success(true) : Result<bool>.NotFound(MovieNotFound);
        }
        catch (DataWriteConflictException)
        {
            return Result<bool>.Conflict("Филмът не можа да се изтрие. Обновете страницата и опитайте отново.");
        }
    }

    private async Task<Result<T>> SaveMovieAsync<T>(
        int? movieId,
        MovieEditRequest request,
        Func<Movie, T> getValue,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<T>.Forbidden(movieId.HasValue
                ? AdminRequired
                : "Само администратор може да създава филми.");
        }

        if (movieId <= 0)
        {
            return Result<T>.ValidationError(InvalidId);
        }

        var title = request.Title?.Trim();
        var posterUrl = CleanOptionalText(request.PosterUrl);
        var genreIds = request.GenreIds.ToHashSet();
        var languageIds = request.LanguageIds.ToHashSet();
        var errors = Validate(request, title, posterUrl);
        if (errors.Count > 0)
        {
            return Result<T>.ValidationError("Проверете отбелязаните полета.", errors);
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        try
        {
            return await session.ExecuteInTransactionAsync(
                IsolationLevel.Serializable,
                async token =>
                {
                    var movie = movieId is int id
                        ? await session.Movies.FindForUpdateAsync(id, token)
                        : new Movie();
                    if (movie is null)
                    {
                        return Result<T>.NotFound(MovieNotFound);
                    }

                    var genres = await session.CatalogLookups.GetGenresAsync(token);
                    var languages = await session.CatalogLookups.GetLanguagesAsync(token);
                    if (!genreIds.IsSubsetOf(genres.Select(genre => genre.Id)))
                    {
                        errors[nameof(request.GenreIds)] = "Избран е непознат жанр.";
                    }
                    if (!languageIds.IsSubsetOf(languages.Select(language => language.Id)))
                    {
                        errors[nameof(request.LanguageIds)] = "Избран е непознат език.";
                    }
                    if (errors.Count > 0)
                    {
                        return Result<T>.ValidationError("Проверете отбелязаните полета.", errors);
                    }

                    movie.Title = title!;
                    movie.ReleaseYear = request.ReleaseYear;
                    movie.DurationMinutes = request.Duration;
                    movie.Description = CleanOptionalText(request.Description);
                    movie.PosterUrl = posterUrl;
                    UpdateLinks(movie, genreIds, languageIds);
                    if (!movieId.HasValue)
                    {
                        session.Movies.Add(movie);
                    }

                    await session.SaveChangesAsync(token);
                    return Result<T>.Success(getValue(movie));
                },
                cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<T>.Conflict(movieId.HasValue
                ? "Данните за филма са променени. Обновете страницата и опитайте отново."
                : "Филмът не можа да се запише. Обновете страницата и опитайте отново.");
        }
    }

    private static Dictionary<string, string> Validate(MovieEditRequest request, string? title, string? posterUrl)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(title) || title.Length > 200)
        {
            errors[nameof(request.Title)] = "Заглавието трябва да е между 1 и 200 символа.";
        }

        var maxYear = DateTime.UtcNow.Year + 2;
        if (request.ReleaseYear < 1888 || request.ReleaseYear > maxYear)
        {
            errors[nameof(request.ReleaseYear)] = $"Годината трябва да е между 1888 и {maxYear}.";
        }

        if (request.Duration is < 1 or > 600)
        {
            errors[nameof(request.Duration)] = "Продължителността трябва да е между 1 и 600 минути.";
        }

        if (posterUrl is not null &&
            (posterUrl.Length > 2048 || !Uri.TryCreate(posterUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrEmpty(uri.Host)))
        {
            errors[nameof(request.PosterUrl)] = "Постерът трябва да е валиден HTTP или HTTPS адрес до 2048 символа.";
        }

        if (request.GenreIds.Count == 0)
        {
            errors[nameof(request.GenreIds)] = "Изберете поне един жанр.";
        }

        if (request.LanguageIds.Count == 0)
        {
            errors[nameof(request.LanguageIds)] = "Изберете поне един език.";
        }

        return errors;
    }

    private static string? CleanOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void UpdateLinks(Movie movie, HashSet<int> genreIds, HashSet<int> languageIds)
    {
        foreach (var link in movie.MovieGenres.Where(link => !genreIds.Contains(link.GenreId)).ToArray())
        {
            movie.MovieGenres.Remove(link);
        }
        foreach (var id in genreIds.Except(movie.MovieGenres.Select(link => link.GenreId)))
        {
            movie.MovieGenres.Add(new MovieGenre { GenreId = id });
        }

        foreach (var link in movie.MovieLanguages.Where(link => !languageIds.Contains(link.LanguageId)).ToArray())
        {
            movie.MovieLanguages.Remove(link);
        }
        foreach (var id in languageIds.Except(movie.MovieLanguages.Select(link => link.LanguageId)))
        {
            movie.MovieLanguages.Add(new MovieLanguage { LanguageId = id });
        }
    }
}
