using Microsoft.EntityFrameworkCore;
using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class MovieRepository(ApplicationDbContext context) : IMovieRepository
{
    public Task<Movie?> FindAsync(int movieId, CancellationToken cancellationToken = default)
    {
        return context.Movies
            .AsNoTracking()
            .Include(movie => movie.MovieGenres)
                .ThenInclude(link => link.Genre)
            .Include(movie => movie.MovieLanguages)
                .ThenInclude(link => link.Language)
            .AsSingleQuery()
            .SingleOrDefaultAsync(movie => movie.Id == movieId, cancellationToken);
    }
}
