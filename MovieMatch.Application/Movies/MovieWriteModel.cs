namespace MovieMatch.Application.Movies;

public sealed class MovieWriteModel
{
    public string Title { get; set; } = string.Empty;

    public string? ImdbId { get; set; }

    public int? TmdbId { get; set; }

    public int ReleaseYear { get; set; }

    public int DurationMinutes { get; set; }

    public string? Description { get; set; }

    public string? PosterUrl { get; set; }

    public IReadOnlyCollection<int> GenreIds { get; set; } = Array.Empty<int>();

    public IReadOnlyCollection<int> LanguageIds { get; set; } = Array.Empty<int>();
}
