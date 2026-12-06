using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

internal sealed class PreferenceRepository(ApplicationDbContext context) : IPreferenceRepository
{
    public async Task<IReadOnlyList<int>> GetGenreIdsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await context.UserPreferredGenres
            .Where(preference => preference.UserId == userId)
            .OrderBy(preference => preference.GenreId)
            .Select(preference => preference.GenreId)
            .ToListAsync(cancellationToken);
    }

    public async Task StageReplacementAsync(
        string userId,
        IReadOnlyCollection<int> genreIds,
        CancellationToken cancellationToken = default)
    {
        var existing = await context.UserPreferredGenres
            .AsTracking()
            .Where(preference => preference.UserId == userId)
            .ToListAsync(cancellationToken);

        var genresToAdd = genreIds.ToHashSet();
        foreach (var preference in existing)
        {
            if (!genresToAdd.Remove(preference.GenreId))
            {
                context.UserPreferredGenres.Remove(preference);
            }
        }

        context.UserPreferredGenres.AddRange(genresToAdd.Select(genreId => new UserPreferredGenre
        {
            UserId = userId,
            GenreId = genreId
        }));
    }
}
