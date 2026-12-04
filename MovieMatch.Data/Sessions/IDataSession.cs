using MovieMatch.Data.Repositories;

namespace MovieMatch.Data.Sessions;

public interface IDataSession : IAsyncDisposable
{
    IMovieRepository Movies { get; }

    ICatalogLookupRepository CatalogLookups { get; }
}
