namespace MovieMatch.Application.Common;

public enum ResultCode
{
    Success,
    ValidationError,
    NotFound,
    Unauthenticated,
    Forbidden,
    Conflict
}