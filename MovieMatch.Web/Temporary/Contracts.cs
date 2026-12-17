// ВРЕМЕННО. Останаха само договорите за страницата „Роли“ и за примерните данни.
// Филмите, жанровете и импортът вече ползват истинските услуги от MovieMatch.Application.
// Страницата „Роли“ (Член 2) очаква GetUsersAsync и Result, а IAccountService на Член 5 има само
// ChangeAdminRoleAsync, който връща bool. Когато Член 5 ги добави, изтрий цялата папка Temporary.
//
// ВНИМАНИЕ: не слагай "using MovieMatch.Web.Temporary" във файл, който ползва и MovieMatch.Application.Common,
// защото Result и ResultCode се повтарят.

namespace MovieMatch.Web.Temporary;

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
