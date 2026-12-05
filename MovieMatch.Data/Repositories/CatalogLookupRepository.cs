using Microsoft.EntityFrameworkCore;

namespace MovieMatch.Data.Repositories;

internal sealed class CatalogLookupRepository(ApplicationDbContext context) : ICatalogLookupRepository
{
    public async Task<IReadOnlyList<CatalogLookupItem>> GetGenresAsync(
        CancellationToken cancellationToken = default)
    {
        return await context.Genres
            .OrderBy(genre => genre.Name)
            .ThenBy(genre => genre.Id)
            .Select(genre => new CatalogLookupItem(genre.Id, genre.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogLookupItem>> GetLanguagesAsync(
        CancellationToken cancellationToken = default)
    {
        return await context.Languages
            .OrderBy(language => language.Name)
            .ThenBy(language => language.Id)
            .Select(language => new CatalogLookupItem(language.Id, language.Name))
            .ToListAsync(cancellationToken);
    }
}
