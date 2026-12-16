namespace MovieMatch.Application.Common;

public enum ResultCode
{
    Success,
    ValidationError,
    NotFound,
    Unauthenticated,
    Conflict,
    Forbidden,
    ExternalUnavailable,
    InvalidExternalResponse
}
