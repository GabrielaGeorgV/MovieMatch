using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public interface IImportRepository
{
    Task<IReadOnlyDictionary<int, int>> FindMovieIdsByTmdbIdsAsync(
        IReadOnlyCollection<int> tmdbIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Genre>> FindGenresByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken = default);

    void AddGenre(Genre genre);

    void AddMovie(Movie movie);
}