// ВРЕМЕННИ договори. Копират имената и полетата от архитектурния проект (т. 4.2.1).
// Когато Член 1 качи истинските в MovieMatch.Application, изтрий цялата папка Temporary
// и смени "using MovieMatch.Web.Temporary" с namespace-а на истинските класове.

namespace MovieMatch.Web.Temporary;

/// <summary>По какво се подреждат филмите в каталога.</summary>
public enum MovieSort
{
    Title,
    Year,
    Rating,
    Duration
}

/// <summary>Какво е избрал потребителят в каталога: търсене, филтри, ред и страница.</summary>
public sealed class MovieSearchQuery
{
    public const int PageSize = 20;

    public string? Title { get; set; }
    public int? GenreId { get; set; }
    public int? LanguageId { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public int? MaxDuration { get; set; }
    public MovieSort Sort { get; set; } = MovieSort.Title;
    public bool Descending { get; set; }
    public int Page { get; set; } = 1;
}

/// <summary>Една страница с резултати и общият брой резултати.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

/// <summary>Данните за една карта на филм в каталога.</summary>
public sealed record MovieCardViewModel(
    int Id,
    string Title,
    int ReleaseYear,
    int Duration,
    IReadOnlyList<string> Genres,
    string? PosterUrl,
    double? AverageRating); // null = още няма оценки

/// <summary>В кой личен списък е филмът.</summary>
public enum ListType
{
    WantToWatch, // „Искам да гледам“
    Watched      // „Гледани“
}

/// <summary>Едно ревю под филма.</summary>
public sealed record ReviewViewModel(
    int Id,
    string AuthorName,
    DateTime CreatedAt,
    DateTime? UpdatedAt,   // null = не е редактирано
    string Content,
    bool IsMine);          // true = ревюто е на влезлия потребител

/// <summary>
/// Всичко за страницата на един филм. Полетата НЕ СА ОПИСАНИ в архитектурата (въпрос 4 в M2-01),
/// затова това е нашето предложение към Член 1.
/// </summary>
public sealed record MovieDetailsViewModel(
    int Id,
    string Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    string? ImdbId,
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Languages,
    double? AverageRating,
    int RatingCount,
    IReadOnlyList<ReviewViewModel> Reviews,
    // Само за влязъл потребител. За гост са null.
    int? MyRating,
    ListType? MyListType,
    DateOnly? MyWatchedAt);

/// <summary>Елемент от падащо меню (жанр или език).</summary>
public sealed record LookupItem(int Id, string Name);

/// <summary>Видове резултат от услугите (т. 4.2.1).</summary>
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

    /// <summary>Грешки по полета. Ключът е името на полето, напр. "YearTo".</summary>
    public IReadOnlyDictionary<string, string> FieldErrors { get; init; } = new Dictionary<string, string>();

    public static Result<T> Success(T value) => new() { Code = ResultCode.Success, Value = value };

    public static Result<T> Validation(string message, Dictionary<string, string> fieldErrors) =>
        new() { Code = ResultCode.ValidationError, Message = message, FieldErrors = fieldErrors };

    public static Result<T> NotFound(string message) =>
        new() { Code = ResultCode.NotFound, Message = message };
}

/// <summary>Каталог на филми (част от IMovieService в архитектурата).</summary>
public interface IMovieService
{
    Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(MovieSearchQuery query, CancellationToken ct = default);

    /// <summary>Един филм по номер. Ако го няма, връща ResultCode.NotFound.</summary>
    Task<Result<MovieDetailsViewModel>> GetMovieAsync(int movieId, CancellationToken ct = default);
}

/// <summary>
/// Списъци за падащите менюта. ТОВА ЛИПСВА в архитектурата (въпрос 1 в M2-01).
/// Името и мястото ще ги реши Член 1.
/// </summary>
public interface ILookupService
{
    Task<IReadOnlyList<LookupItem>> GetGenresAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LookupItem>> GetLanguagesAsync(CancellationToken ct = default);
}
