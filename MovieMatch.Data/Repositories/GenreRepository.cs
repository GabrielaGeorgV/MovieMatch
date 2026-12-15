using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class GenreRepository(ApplicationDbContext context) : IGenreRepository
{
    public async Task<IReadOnlyList<GenreListItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.Genres
            .OrderBy(genre => genre.Name)
            .ThenBy(genre => genre.Id)
            .Select(genre => new GenreListItem(genre.Id, genre.Name, genre.MovieGenres.Count))
            .ToListAsync(cancellationToken);
    }

    public Task<Genre?> FindAsync(int id, CancellationToken cancellationToken = default)
    {
        return context.Genres.SingleOrDefaultAsync(genre => genre.Id == id, cancellationToken);
    }

    public Task<bool> NameExistsAsync(string name, int? excludedId, CancellationToken cancellationToken = default)
    {
        return context.Genres.AnyAsync(genre => genre.Name == name && genre.Id != excludedId, cancellationToken);
    }

    public Task<bool> IsOnlyGenreForAnyMovieAsync(int id, CancellationToken cancellationToken = default)
    {
        return context.MovieGenres
            .Where(link => link.GenreId == id)
            .AnyAsync(link => !context.MovieGenres.Any(other =>
                other.MovieId == link.MovieId && other.GenreId != id), cancellationToken);
    }

    public async Task RemoveLinksAsync(int id, CancellationToken cancellationToken = default)
    {
        await context.MovieGenres.Where(link => link.GenreId == id).ExecuteDeleteAsync(cancellationToken);
        await context.UserPreferredGenres.Where(link => link.GenreId == id).ExecuteDeleteAsync(cancellationToken);
    }

    public void Add(Genre genre) => context.Genres.Add(genre);

    public void Remove(Genre genre) => context.Genres.Remove(genre);
}
