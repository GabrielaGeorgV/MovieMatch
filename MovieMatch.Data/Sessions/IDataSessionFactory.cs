namespace MovieMatch.Data.Sessions;

public interface IDataSessionFactory
{
    Task<IDataSession> CreateAsync(CancellationToken cancellationToken = default);
}
