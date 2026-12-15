using System.Data;
using MovieMatch.Data.Repositories;

namespace MovieMatch.Data.Sessions;

public interface IDataSession : IAsyncDisposable
{
    IMovieRepository Movies { get; }

    IGenreRepository Genres { get; }

    ICatalogLookupRepository CatalogLookups { get; }

    IRatingRepository Ratings { get; }

    IListRepository Lists { get; }

    IReviewRepository Reviews { get; }

    IPreferenceRepository Preferences { get; }

    IImportRepository Imports { get; }

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task SaveChangesInTransactionAsync(
        IsolationLevel isolationLevel,
        Func<CancellationToken, Task> stageChanges,
        CancellationToken cancellationToken = default);

    Task<T> ExecuteInTransactionAsync<T>(
        IsolationLevel isolationLevel,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
