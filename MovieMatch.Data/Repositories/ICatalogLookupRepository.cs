namespace MovieMatch.Data.Repositories;

public interface ICatalogLookupRepository
{
    Task<IReadOnlyList<CatalogLookupItem>> GetGenresAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CatalogLookupItem>> GetLanguagesAsync(CancellationToken cancellationToken = default);
}
