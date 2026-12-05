using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Repositories;

namespace MovieMatch.Data.Sessions;

internal sealed class EfDataSession(ApplicationDbContext context) : IDataSession
{
    public IMovieRepository Movies { get; } = new MovieRepository(context);

    public ICatalogLookupRepository CatalogLookups { get; } = new CatalogLookupRepository(context);

    public IRatingRepository Ratings { get; } = new RatingRepository(context);

    public IListRepository Lists { get; } = new ListRepository(context);

    public IReviewRepository Reviews { get; } = new ReviewRepository(context);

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
        catch (DbUpdateException exception) when (exception.InnerException is SqlException
            { Number: 2601 or 2627 or 547 or 1205 })
        {
            throw new DataWriteConflictException(exception);
        }
    }

    public ValueTask DisposeAsync()
    {
        return context.DisposeAsync();
    }
}
