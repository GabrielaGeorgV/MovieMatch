using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Lookups;

public sealed class LookupService(IDataSessionFactory sessionFactory) : ILookupService
{
    public async Task<IReadOnlyList<LookupItem>> GetGenresAsync(
        CancellationToken cancellationToken = default)
    {
        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var genres = await session.CatalogLookups.GetGenresAsync(cancellationToken);
        return genres.Select(genre => new LookupItem(genre.Id, genre.Name)).ToArray();
    }

    public async Task<IReadOnlyList<LookupItem>> GetLanguagesAsync(
        CancellationToken cancellationToken = default)
    {
        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var languages = await session.CatalogLookups.GetLanguagesAsync(cancellationToken);
        return languages.Select(language => new LookupItem(language.Id, language.Name)).ToArray();
    }
}
