using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public interface IGenreRepository
{
    Task<IReadOnlyList<GenreListItem>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Genre?> FindAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(string name, int? excludedId, CancellationToken cancellationToken = default);

    void Add(Genre genre);
}
