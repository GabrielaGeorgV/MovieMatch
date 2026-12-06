using System.Data;
using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Preferences;

public sealed class PreferenceService(IDataSessionFactory sessionFactory, ICurrentUser currentUser)
    : IPreferenceService
{
    public async Task<Result<IReadOnlyList<int>>> GetMyGenresAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<IReadOnlyList<int>>.Unauthenticated(
                "Влез в профила си, за да видиш любимите си жанрове.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var genreIds = await session.Preferences.GetGenreIdsAsync(userId, cancellationToken);
        return Result<IReadOnlyList<int>>.Success(genreIds);
    }

    public async Task<Result<IReadOnlyList<int>>> SetGenresAsync(
        IReadOnlyList<int> genreIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(genreIds);

        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<IReadOnlyList<int>>.Unauthenticated(
                "Влез в профила си, за да запишеш любимите си жанрове.");
        }

        var selectedIds = genreIds.Distinct().Order().ToArray();
        await using var session = await sessionFactory.CreateAsync(cancellationToken);

        if (selectedIds.Length > 0)
        {
            var available = await session.CatalogLookups.GetGenresAsync(cancellationToken);
            var availableIds = available.Select(genre => genre.Id).ToHashSet();
            if (selectedIds.Any(id => !availableIds.Contains(id)))
            {
                return Result<IReadOnlyList<int>>.ValidationError(
                    "Един или повече от избраните жанрове не съществуват.");
            }
        }

        try
        {
            await session.SaveChangesInTransactionAsync(
                IsolationLevel.Serializable,
                token => session.Preferences.StageReplacementAsync(userId, selectedIds, token),
                cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<IReadOnlyList<int>>.Conflict(
                "Предпочитанията или жанровете са променени. Обнови страницата и опитай отново.");
        }

        return Result<IReadOnlyList<int>>.Success(selectedIds);
    }
}
