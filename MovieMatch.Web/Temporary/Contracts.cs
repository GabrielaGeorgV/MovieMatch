// ВРЕМЕННИ договори САМО за администрацията: филми, жанрове, роли и импорт от TMDB.
//
// Каталогът, страницата на филм, „Моите списъци“, профилът и препоръките вече ползват
// истинските услуги на Член 1 от MovieMatch.Application. Тук остава само това, което
// Член 3 (администрация и импорт) и Член 5 (роли) още не са качили в master.
// Когато го качат: в страниците от папка Admin смени "@using MovieMatch.Web.Temporary"
// с истинските namespace-и и изтрий цялата папка Temporary.
//
// ВНИМАНИЕ: не слагай "using MovieMatch.Web.Temporary" във файл, който ползва и MovieMatch.Application.*,
// защото някои имена се повтарят (Result, PagedResult, MovieCardViewModel, LookupItem).

namespace MovieMatch.Web.Temporary;

/// <summary>Търсене в административния списък с филми: заглавие и страница.</summary>
public sealed class MovieSearchQuery
{
    public const int PageSize = 20;

    public string? Title { get; set; }
    public int Page { get; set; } = 1;
}

/// <summary>Една страница с резултати и общият брой резултати.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

/// <summary>Един ред в административния списък с филми.</summary>
public sealed record MovieCardViewModel(
    int Id,
    string Title,
    int ReleaseYear,
    int Duration,
    IReadOnlyList<string> Genres,
    string? PosterUrl,
    double? AverageRating); // null = още няма оценки

/// <summary>Един филм във формата за редакция. TmdbId е попълнен само при импортирани филми.</summary>
public sealed record AdminMovieViewModel(
    int Id,
    string Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    int? TmdbId,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<int> LanguageIds);

/// <summary>Елемент от списък с отметки (жанр или език).</summary>
public sealed record LookupItem(int Id, string Name);

/// <summary>Видове резултат от временните услуги.</summary>
public enum ResultCode
{
    Success,
    ValidationError,
    Unauthenticated,
    Forbidden,
    NotFound,
    Conflict,
    ExternalUnavailable,
    InvalidExternalResponse
}

/// <summary>Резултат от услуга: стойност при успех или съобщение и грешки по полета.</summary>
public sealed class Result<T>
{
    public bool IsSuccess => Code == ResultCode.Success;
    public T? Value { get; init; }
    public ResultCode Code { get; init; }
    public string? Message { get; init; }

    /// <summary>Грешки по полета. Ключът е името на полето, напр. "Title".</summary>
    public IReadOnlyDictionary<string, string> FieldErrors { get; init; } = new Dictionary<string, string>();

    public static Result<T> Success(T value) => new() { Code = ResultCode.Success, Value = value };

    public static Result<T> Validation(string message, Dictionary<string, string> fieldErrors) =>
        new() { Code = ResultCode.ValidationError, Message = message, FieldErrors = fieldErrors };

    public static Result<T> NotFound(string message) =>
        new() { Code = ResultCode.NotFound, Message = message };

    public static Result<T> Forbidden(string message) =>
        new() { Code = ResultCode.Forbidden, Message = message };

    public static Result<T> Conflict(string message) =>
        new() { Code = ResultCode.Conflict, Message = message };

    public static Result<T> ExternalUnavailable(string message) =>
        new() { Code = ResultCode.ExternalUnavailable, Message = message };

    public static Result<T> Unauthenticated() =>
        new() { Code = ResultCode.Unauthenticated, Message = "Трябва да влезете в профила си." };

    /// <summary>Грешка в едно поле, напр. ("Name", "Името на жанра е задължително.").</summary>
    public static Result<T> Invalid(string field, string message) =>
        Validation(message, new Dictionary<string, string> { [field] = message });
}

// =====================================================================
// Филми (FR-40, FR-44) — ще ги направи Член 3
// =====================================================================

public interface IAdminMovieService
{
    Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(MovieSearchQuery query, CancellationToken ct = default);

    /// <summary>Един филм за формата за редакция. Ако го няма, връща ResultCode.NotFound.</summary>
    Task<Result<AdminMovieViewModel>> GetMovieAsync(int movieId, CancellationToken ct = default);

    Task<Result<AdminMovieViewModel>> CreateAsync(CreateMovieDto dto, CancellationToken ct = default);

    Task<Result<AdminMovieViewModel>> UpdateAsync(int id, UpdateMovieDto dto, CancellationToken ct = default);

    /// <summary>Изтрива филма заедно с оценките, ревютата и записите в списъци.</summary>
    Task<Result<bool>> DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>Жанрове и езици за отметките във формите на администрацията.</summary>
public interface IAdminLookupService
{
    Task<IReadOnlyList<LookupItem>> GetGenresAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LookupItem>> GetLanguagesAsync(CancellationToken ct = default);
}

/// <summary>Данни за нов филм.</summary>
public sealed record CreateMovieDto(
    string Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<int> LanguageIds);

/// <summary>Данни за редакция на филм. TMDB номерът не се променя.</summary>
public sealed record UpdateMovieDto(
    string Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<int> LanguageIds);

// =====================================================================
// Жанрове (FR-40) — ще ги направи Член 3
// =====================================================================

/// <summary>Жанр в администрацията. MovieCount е за предупреждение при изтриване.</summary>
public sealed record GenreViewModel(int Id, string Name, int MovieCount);

public interface IGenreService
{
    Task<Result<IReadOnlyList<GenreViewModel>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<GenreViewModel>> CreateAsync(string name, CancellationToken ct = default);
    Task<Result<GenreViewModel>> UpdateAsync(int id, string name, CancellationToken ct = default);
    Task<Result<bool>> DeleteAsync(int id, CancellationToken ct = default);
}

// =====================================================================
// Роли (FR-03) — Член 5 ги прави в клона feature/identity-auth
// =====================================================================

/// <summary>Потребител в страницата с роли.</summary>
public sealed record UserViewModel(string Id, string Email, bool IsAdmin, bool IsMe);

public interface IAccountService
{
    Task<Result<IReadOnlyList<UserViewModel>>> GetUsersAsync(CancellationToken ct = default);

    /// <summary>Дава (grant = true) или отнема администраторска роля. Последният администратор я запазва.</summary>
    Task<Result<bool>> ChangeAdminRoleAsync(string targetUserId, bool grant, CancellationToken ct = default);
}

// =====================================================================
// Импорт от TMDB (FR-41–FR-43) — ще го направи Член 3
// Филмът се разпознава само по TmdbId. IMDb не се ползва.
// =====================================================================

/// <summary>Един резултат от търсенето в TMDB.</summary>
public sealed record ImportSearchItemViewModel(
    int TmdbId,
    string Title,
    int? ReleaseYear,
    string? PosterUrl,
    int? ExistingMovieId);   // не е null, ако филмът вече е в нашия каталог

/// <summary>Предварителен преглед. Нищо не е записано. null = TMDB няма тази информация.</summary>
public sealed record ImportPreviewViewModel(
    int TmdbId,
    string? Title,
    int? ReleaseYear,
    int? Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<string> GenreNames,      // имената от TMDB; може да има нови за нас
    IReadOnlyList<int> SuggestedLanguageIds,
    int? ExistingMovieId);

/// <summary>Данните след допълване от администратора.</summary>
public sealed record ImportMovieDto(
    int TmdbId,
    string Title,
    int ReleaseYear,
    int Duration,
    IReadOnlyList<string> GenreNames,      // непознатите жанрове се създават ЕДВА при потвърждение
    IReadOnlyList<int> LanguageIds,
    string? Description,
    string? PosterUrl);

/// <summary>Created = true за нов филм, false ако вече го има (FR-42).</summary>
public sealed record ImportResultViewModel(int MovieId, bool Created);

public interface IImportService
{
    /// <summary>Търсене по заглавие или TMDB номер.</summary>
    Task<Result<IReadOnlyList<ImportSearchItemViewModel>>> SearchAsync(string term, CancellationToken ct = default);

    /// <summary>Пълните данни за един филм от TMDB. Не записва нищо.</summary>
    Task<Result<ImportPreviewViewModel>> PreviewAsync(int tmdbId, CancellationToken ct = default);

    /// <summary>Записва филма и новите жанрове заедно. При грешка не остава нищо записано.</summary>
    Task<Result<ImportResultViewModel>> ConfirmAsync(ImportMovieDto dto, CancellationToken ct = default);
}
