using Microsoft.EntityFrameworkCore;

namespace MovieMatch.Data.Sessions;

public sealed class EfDataSessionFactory(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IDataSessionFactory
{
    public async Task<IDataSession> CreateAsync(CancellationToken cancellationToken = default)
    {
        var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return new EfDataSession(context);
    }
}
