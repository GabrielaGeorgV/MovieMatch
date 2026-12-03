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

/// <summary>Резултат след оценяване: моята оценка, новата средна и в кой списък е филмът сега.</summary>
public sealed record RatingViewModel(
    int MovieId,
    int MyRating,
    double? AverageRating,
    int RatingCount,
    ListType? MyListType);

/// <summary>Един филм в личен списък.</summary>
public sealed record ListItemViewModel(
    MovieCardViewModel Movie,
    ListType Type,
    DateTime AddedAt,
    DateOnly? WatchedAt,
    int? MyRating);

/// <summary>
/// Двата лични списъка. ЧЕТЕНЕТО ЛИПСВА в архитектурата (въпрос 2 в M2-01) — това е нашето предложение.
/// </summary>
public sealed record MyListsViewModel(
    IReadOnlyList<ListItemViewModel> WantToWatch,
    IReadOnlyList<ListItemViewModel> Watched);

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

    public static Result<T> Forbidden(string message) =>
        new() { Code = ResultCode.Forbidden, Message = message };

    public static Result<T> Conflict(string message) =>
        new() { Code = ResultCode.Conflict, Message = message };

    public static Result<T> ExternalUnavailable(string message) =>
        new() { Code = ResultCode.ExternalUnavailable, Message = message };

    public static Result<T> Unauthenticated() =>
        new() { Code = ResultCode.Unauthenticated, Message = "Трябва да влезете в профила си." };

    /// <summary>Грешка в едно поле, напр. ("Content", "Ревюто не може да е празно.").</summary>
    public static Result<T> Invalid(string field, string message) =>
        Validation(message, new Dictionary<string, string> { [field] = message });
}

/// <summary>Каталог на филми (част от IMovieService в архитектурата).</summary>
public interface IMovieService
{
    Task<Result<PagedResult<MovieCardViewModel>>> GetMoviesAsync(MovieSearchQuery query, CancellationToken ct = default);

    /// <summary>Един филм по номер. Ако го няма, връща ResultCode.NotFound.</summary>
    Task<Result<MovieDetailsViewModel>> GetMovieAsync(int movieId, CancellationToken ct = default);

    // ----- Само администратор (FR-40, FR-44) -----

    Task<Result<MovieDetailsViewModel>> CreateAsync(CreateMovieDto dto, CancellationToken ct = default);

    Task<Result<MovieDetailsViewModel>> UpdateAsync(int id, UpdateMovieDto dto, CancellationToken ct = default);

    /// <summary>Изтрива филма заедно с оценките, ревютата и записите в списъци.</summary>
    Task<Result<bool>> DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>Данни за нов филм (т. 4.2.1).</summary>
public sealed record CreateMovieDto(
    string Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<int> LanguageIds);

/// <summary>Данни за редакция на филм. IMDb ID не се променя (т. 4.2.1).</summary>
public sealed record UpdateMovieDto(
    string Title,
    int ReleaseYear,
    int Duration,
    string? Description,
    string? PosterUrl,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<int> LanguageIds);

/// <summary>Жанр в администрацията. MovieCount е наше предложение — за предупреждение при изтриване.</summary>
public sealed record GenreViewModel(int Id, string Name, int MovieCount);

/// <summary>Жанрове (само администратор). GetAllAsync ЛИПСВА в архитектурата (въпрос 1 в M2-01).</summary>
public interface IGenreService
{
    Task<Result<IReadOnlyList<GenreViewModel>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<GenreViewModel>> CreateAsync(string name, CancellationToken ct = default);
    Task<Result<GenreViewModel>> UpdateAsync(int id, string name, CancellationToken ct = default);
    Task<Result<bool>> DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>Потребител в страницата с роли.</summary>
public sealed record UserViewModel(string Id, string Email, bool IsAdmin, bool IsMe);

/// <summary>Роли (FR-03). GetUsersAsync ЛИПСВА в архитектурата (въпрос 8 в M2-01).</summary>
public interface IAccountService
{
    Task<Result<IReadOnlyList<UserViewModel>>> GetUsersAsync(CancellationToken ct = default);

    /// <summary>Дава (grant = true) или отнема администраторска роля. Последният администратор я запазва.</summary>
    Task<Result<bool>> ChangeAdminRoleAsync(string targetUserId, bool grant, CancellationToken ct = default);
}

/// <summary>Оценки 1–5 (FR-20, FR-23). Само за влязъл потребител.</summary>
public interface IRatingService
{
    /// <summary>Поставя или сменя оценката. Филмът автоматично отива в „Гледани“.</summary>
    Task<Result<RatingViewModel>> SetAsync(int movieId, int value, CancellationToken ct = default);

    /// <summary>Изтрива оценката. Филмът остава в „Гледани“.</summary>
    Task<Result<bool>> DeleteAsync(int movieId, CancellationToken ct = default);
}

/// <summary>Едно ревю на потребител за филм (FR-21).</summary>
public interface IReviewService
{
    /// <summary>Създава ревю или редактира съществуващото. 1–2000 символа.</summary>
    Task<Result<ReviewViewModel>> SaveAsync(int movieId, string content, CancellationToken ct = default);

    Task<Result<bool>> DeleteAsync(int movieId, CancellationToken ct = default);
}

/// <summary>Списъци „Искам да гледам“ и „Гледани“ (FR-22).</summary>
public interface IListService
{
    /// <summary>Двата списъка на текущия потребител. Най-новите са най-отгоре.</summary>
    Task<Result<MyListsViewModel>> GetMyListsAsync(CancellationToken ct = default);

    /// <summary>Слага филма в списък. Ако вече е в другия, го премества. Повторно добавяне не дублира.</summary>
    Task<Result<ListItemViewModel>> MoveAsync(int movieId, ListType type, DateOnly? watchedAt, CancellationToken ct = default);

    /// <summary>Маха филма от списъците. Оценката и ревюто остават.</summary>
    Task<Result<bool>> RemoveAsync(int movieId, CancellationToken ct = default);
}

/// <summary>Любими жанрове на текущия потребител (FR-30).</summary>
public interface IPreferenceService
{
    /// <summary>Текущите любими жанрове. ЛИПСВА в архитектурата (въпрос 3 в M2-01) — наше предложение.</summary>
    Task<Result<IReadOnlyList<int>>> GetMyGenresAsync(CancellationToken ct = default);

    /// <summary>Заменя любимите жанрове. Празен списък ги изчиства. Връща записаните (без повторения).</summary>
    Task<Result<IReadOnlyList<int>>> SetGenresAsync(IReadOnlyList<int> genreIds, CancellationToken ct = default);
}

/// <summary>Незадължителни ограничения за препоръките (FR-32).</summary>
public sealed class RecommendationQuery
{
    public int? LanguageId { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public int? MaxDuration { get; set; }
}

/// <summary>Какво връщат препоръките.</summary>
public enum RecommendationState
{
    Ready,          // има препоръки
    NoPreferences,  // няма любими жанрове и няма оценки 4–5
    NoMatches       // има предпочитания, но нито един филм не отговаря
}

/// <summary>Една препоръка: карта на филма, жанрово съвпадение (0–1) и обяснение.</summary>
public sealed record RecommendationViewModel(
    MovieCardViewModel MovieCard,
    double Score,
    string Explanation,
    ListType? MyListType); // наше предложение: за бутона „Искам да гледам“

public sealed record RecommendationPageViewModel(
    RecommendationState State,
    IReadOnlyList<RecommendationViewModel> Items);

/// <summary>Жанрови препоръки (т. 5.2.1 от архитектурата).</summary>
public interface IRecommendationService
{
    Task<Result<RecommendationPageViewModel>> GetAsync(RecommendationQuery query, CancellationToken ct = default);
}

// =====================================================================
// Импорт от TMDB (FR-41–FR-43). В архитектурата е IMDb/AWS — това е НАШЕТО ПРЕДЛОЖЕНИЕ за TMDB.
// Разликата: филмът се разпознава по TmdbId (винаги го има), а ImdbId е по желание.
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
    string? ImdbId,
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
    string? ImdbId,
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
    /// <summary>Търсене по заглавие, IMDb ID (tt…) или TMDB номер.</summary>
    Task<Result<IReadOnlyList<ImportSearchItemViewModel>>> SearchAsync(string term, CancellationToken ct = default);

    /// <summary>Пълните данни за един филм от TMDB. Не записва нищо.</summary>
    Task<Result<ImportPreviewViewModel>> PreviewAsync(int tmdbId, CancellationToken ct = default);

    /// <summary>Записва филма и новите жанрове заедно. При грешка не остава нищо записано.</summary>
    Task<Result<ImportResultViewModel>> ConfirmAsync(ImportMovieDto dto, CancellationToken ct = default);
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
