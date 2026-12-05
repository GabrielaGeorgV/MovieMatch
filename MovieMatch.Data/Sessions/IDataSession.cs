using MovieMatch.Data.Repositories;

namespace MovieMatch.Data.Sessions;

public interface IDataSession : IAsyncDisposable
{
    IMovieRepository Movies { get; }

    ICatalogLookupRepository CatalogLookups { get; }

    IRatingRepository Ratings { get; }

    IListRepository Lists { get; }

    IReviewRepository Reviews { get; }

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
