namespace MovieMatch.Application.Lookups;

public interface ILookupService
{
    Task<IReadOnlyList<LookupItem>> GetGenresAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LookupItem>> GetLanguagesAsync(CancellationToken cancellationToken = default);
}
