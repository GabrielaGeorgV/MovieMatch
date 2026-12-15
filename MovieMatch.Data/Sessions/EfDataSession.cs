using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Repositories;

namespace MovieMatch.Data.Sessions;

internal sealed class EfDataSession(ApplicationDbContext context) : IDataSession
{
    public IMovieRepository Movies { get; } = new MovieRepository(context);

    public IGenreRepository Genres { get; } = new GenreRepository(context);

    public ICatalogLookupRepository CatalogLookups { get; } = new CatalogLookupRepository(context);

    public IRatingRepository Ratings { get; } = new RatingRepository(context);

    public IListRepository Lists { get; } = new ListRepository(context);

    public IReviewRepository Reviews { get; } = new ReviewRepository(context);

    public IPreferenceRepository Preferences { get; } = new PreferenceRepository(context);

    public IImportRepository Imports { get; } = new ImportRepository(context);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new DataWriteConflictException(exception);
        }
        catch (Exception exception) when (IsSqlWriteConflict(exception))
        {
            throw new DataWriteConflictException(exception);
        }
    }

    public Task SaveChangesInTransactionAsync(
        IsolationLevel isolationLevel,
        Func<CancellationToken, Task> stageChanges,
        CancellationToken cancellationToken = default)
    {
        return ExecuteInTransactionAsync(
            isolationLevel,
            async token =>
            {
                await stageChanges(token);
                await SaveChangesAsync(token);
                return true;
            },
            cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        IsolationLevel isolationLevel,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(
                isolationLevel,
                cancellationToken);
            var result = await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception exception) when (IsSqlWriteConflict(exception))
        {
            throw new DataWriteConflictException(exception);
        }
    }

    public ValueTask DisposeAsync()
    {
        return context.DisposeAsync();
    }

    private static bool IsSqlWriteConflict(Exception exception)
    {
        // SQL Server's EF execution strategy wraps transient errors in InvalidOperationException.
        if (exception is InvalidOperationException { InnerException: { } executionError })
        {
            exception = executionError;
        }

        if (exception is DbUpdateException { InnerException: { } updateError })
        {
            exception = updateError;
        }

        return exception is SqlException { Number: 2601 or 2627 or 547 or 1205 or 1222 };
    }
}
