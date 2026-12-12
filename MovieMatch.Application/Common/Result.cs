namespace MovieMatch.Application.Common;

public sealed class Result<T>
{
    private static readonly IReadOnlyDictionary<string, string> NoFieldErrors =
        new Dictionary<string, string>();

    private Result(
        T? value,
        ResultCode code,
        string? message,
        IReadOnlyDictionary<string, string>? fieldErrors = null)
    {
        Value = value;
        Code = code;
        Message = message;
        FieldErrors = fieldErrors ?? NoFieldErrors;
    }

    public bool IsSuccess => Code == ResultCode.Success;
    public T? Value { get; }
    public ResultCode Code { get; }
    public string? Message { get; }
    public IReadOnlyDictionary<string, string> FieldErrors { get; }

    public static Result<T> Success(T value) => new(value, ResultCode.Success, null);

    public static Result<T> ValidationError(
        string message,
        IReadOnlyDictionary<string, string>? fieldErrors = null) =>
        new(default, ResultCode.ValidationError, message, fieldErrors);

    public static Result<T> NotFound(string message) => new(default, ResultCode.NotFound, message);

    public static Result<T> Unauthenticated(string message) =>
        new(default, ResultCode.Unauthenticated, message);

    public static Result<T> Forbidden(string message) =>
        new(default, ResultCode.Forbidden, message);

    public static Result<T> Conflict(string message) => new(default, ResultCode.Conflict, message);

    public static Result<T> ExternalUnavailable(string message) =>
        new(default, ResultCode.ExternalUnavailable, message);

    public static Result<T> InvalidExternalResponse(string message) =>
        new(default, ResultCode.InvalidExternalResponse, message);
}