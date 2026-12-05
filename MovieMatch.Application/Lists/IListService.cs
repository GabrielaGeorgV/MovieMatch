using MovieMatch.Application.Common;
using MovieMatch.Data.Entities;

namespace MovieMatch.Application.Lists;

public interface IListService
{
    Task<Result<MyListsViewModel>> GetMyListsAsync(CancellationToken cancellationToken = default);

    Task<Result<ListItemViewModel>> MoveAsync(
        int movieId,
        ListType type,
        DateOnly? watchedAt = null,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> RemoveAsync(int movieId, CancellationToken cancellationToken = default);
}
