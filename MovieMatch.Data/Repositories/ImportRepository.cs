using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class ImportRepository(ApplicationDbContext context) : IImportRepository
{
    public async Task<IReadOnlyDictionary<int, int>> FindMovieIdsByTmdbIdsAsync(
        IReadOnlyCollection<int> tmdbIds,
        CancellationToken cancellationToken = default)
    {
        if (tmdbIds.Count == 0)
        {
            return new Dictionary<int, int>();
        }

        return await context.Movies
            .AsNoTracking()
            .Where(movie => movie.TmdbId != null && tmdbIds.Contains(movie.TmdbId.Value))
            .ToDictionaryAsync(
                movie => movie.TmdbId!.Value,
                movie => movie.Id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Genre>> FindGenresByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken = default)
    {
        if (names.Count == 0)
        {
            return [];
        }

        return await context.Genres
            .Where(genre => names.Contains(genre.Name))
            .ToListAsync(cancellationToken);
    }

    public void AddGenre(Genre genre)
    {
        context.Genres.Add(genre);
    }

    public void AddMovie(Movie movie)
    {
        context.Movies.Add(movie);
    }
}