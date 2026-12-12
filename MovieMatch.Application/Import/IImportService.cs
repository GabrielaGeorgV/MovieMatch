using MovieMatch.Application.Common;

namespace MovieMatch.Application.Import;

public interface IImportService
{
    Task<Result<IReadOnlyList<ImportSearchItemViewModel>>> SearchAsync(
        string term,
        CancellationToken cancellationToken = default);

    Task<Result<ImportPreviewViewModel>> PreviewAsync(
        int tmdbId,
        CancellationToken cancellationToken = default);

    Task<Result<ImportResultViewModel>> ConfirmAsync(
        ImportMovieDto dto,
        CancellationToken cancellationToken = default);
}