using MovieMatch.Application.Common;
using MovieMatch.Application.Lookups;

namespace MovieMatch.Application.Genres;

public interface IGenreService
{
    Task<Result<IReadOnlyList<GenreViewModel>>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Result<LookupItem>> CreateAsync(string? name, CancellationToken cancellationToken = default);

    Task<Result<LookupItem>> UpdateAsync(int id, string? name, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
