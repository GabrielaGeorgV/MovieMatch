using System.Data;
using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Application.Lookups;
using MovieMatch.Data.Entities;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Genres;

public sealed class GenreService(IDataSessionFactory sessionFactory, IAccessGuard accessGuard) : IGenreService
{
    private const int MaxNameLength = 50;
    private const string AdminRequired = "Само администратор може да управлява жанровете.";

    public async Task<Result<IReadOnlyList<GenreViewModel>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<IReadOnlyList<GenreViewModel>>.Forbidden(AdminRequired);
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var genres = await session.Genres.GetAllAsync(cancellationToken);
        return Result<IReadOnlyList<GenreViewModel>>.Success(
            genres.Select(genre => new GenreViewModel(genre.Id, genre.Name, genre.MovieCount)).ToArray());
    }

    public Task<Result<LookupItem>> CreateAsync(string? name, CancellationToken cancellationToken = default)
    {
        return SaveAsync(null, name, cancellationToken);
    }

    public Task<Result<LookupItem>> UpdateAsync(
        int id,
        string? name,
        CancellationToken cancellationToken = default)
    {
        return SaveAsync(id, name, cancellationToken);
    }

    public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<bool>.Forbidden(AdminRequired);
        }

        if (id <= 0)
        {
            return Result<bool>.ValidationError("Идентификаторът на жанра трябва да е положително число.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        try
        {
            return await session.ExecuteInTransactionAsync(
                IsolationLevel.Serializable,
                async token =>
                {
                    var genre = await session.Genres.FindAsync(id, token);
                    if (genre is null)
                    {
                        return Result<bool>.NotFound("Жанрът не е намерен.");
                    }

                    if (await session.Genres.IsOnlyGenreForAnyMovieAsync(id, token))
                    {
                        return Result<bool>.Conflict(
                            $"„{genre.Name}“ е единственият жанр на поне един филм. Първо добавете друг жанр към тези филми.");
                    }

                    await session.Genres.RemoveLinksAsync(id, token);
                    session.Genres.Remove(genre);
                    await session.SaveChangesAsync(token);
                    return Result<bool>.Success(true);
                },
                cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<bool>.Conflict("Данните за жанровете са променени. Обновете страницата и опитайте отново.");
        }
    }

    private async Task<Result<LookupItem>> SaveAsync(int? id, string? name, CancellationToken cancellationToken)
    {
        if (!await accessGuard.RequireAdminAsync(cancellationToken))
        {
            return Result<LookupItem>.Forbidden(AdminRequired);
        }

        if (id is <= 0)
        {
            return Result<LookupItem>.ValidationError("Идентификаторът на жанра трябва да е положително число.");
        }

        var cleanName = name?.Trim();
        if (string.IsNullOrEmpty(cleanName) || cleanName.Length > MaxNameLength)
        {
            return InvalidName($"Името на жанра трябва да е между 1 и {MaxNameLength} символа.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var genre = id.HasValue ? await session.Genres.FindAsync(id.Value, cancellationToken) : new Genre();
        if (genre is null)
        {
            return Result<LookupItem>.NotFound("Жанрът не е намерен.");
        }

        if (await session.Genres.NameExistsAsync(cleanName, id, cancellationToken))
        {
            return InvalidName("Вече има жанр с това име.");
        }

        genre.Name = cleanName;
        if (!id.HasValue)
        {
            session.Genres.Add(genre);
        }

        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<LookupItem>.Conflict("Данните за жанровете са променени. Обновете страницата и опитайте отново.");
        }

        return Result<LookupItem>.Success(new LookupItem(genre.Id, genre.Name));
    }

    private static Result<LookupItem> InvalidName(string message)
    {
        return Result<LookupItem>.ValidationError(message, new Dictionary<string, string> { ["Name"] = message });
    }
}
