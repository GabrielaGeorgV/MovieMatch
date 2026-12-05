using MovieMatch.Data.Repositories;

namespace MovieMatch.Data.Sessions;

internal sealed class EfDataSession(ApplicationDbContext context) : IDataSession
{
    public IMovieRepository Movies { get; } = new MovieRepository(context);

    public ICatalogLookupRepository CatalogLookups { get; } = new CatalogLookupRepository(context);

    public ValueTask DisposeAsync()
    {
        return context.DisposeAsync();
    }
}
