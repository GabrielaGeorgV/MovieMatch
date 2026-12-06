namespace MovieMatch.Data.Repositories;

public sealed record RatedMovieGenresData(int Value, IReadOnlyList<int> GenreIds);
