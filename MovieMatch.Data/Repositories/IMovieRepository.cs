using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Repositories;

public interface IMovieRepository
{
    Task<Movie?> FindAsync(int movieId, CancellationToken cancellationToken = default);
}
