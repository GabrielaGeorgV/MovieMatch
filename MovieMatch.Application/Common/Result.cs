namespace MovieMatch.Application.Common;

public sealed class Result<T>
{
    private Result(T? value, ResultCode code, string? message)
    {
        Value = value;
        Code = code;
        Message = message;
    }

    public bool IsSuccess => Code == ResultCode.Success;
    public T? Value { get; }
    public ResultCode Code { get; }
    public string? Message { get; }

    public static Result<T> Success(T value) => new(value, ResultCode.Success, null);

    public static Result<T> ValidationError(string message) =>
        new(default, ResultCode.ValidationError, message);

    public static Result<T> NotFound(string message) => new(default, ResultCode.NotFound, message);

    public static Result<T> Unauthenticated(string message) =>
        new(default, ResultCode.Unauthenticated, message);

    public static Result<T> Forbidden(string message) =>
    new(default, ResultCode.Forbidden, message);

    public static Result<T> Conflict(string message) => new(default, ResultCode.Conflict, message);
}
