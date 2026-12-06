namespace MovieMatch.Data.Repositories;

public sealed record MovieFilter(
    string? Title,
    int? GenreId,
    int? LanguageId,
    int? YearFrom,
    int? YearTo,
    int? MaxDuration,
    MovieSearchOrder Sort,
    bool Descending,
    int Page,
    int PageSize);
