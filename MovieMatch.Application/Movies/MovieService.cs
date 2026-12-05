using MovieMatch.Application.Common;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Movies;

public sealed class MovieService(IDataSessionFactory sessionFactory) : IMovieService
{
    public async Task<Result<MovieDetailsViewModel>> GetMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        if (movieId <= 0)
        {
            return Result<MovieDetailsViewModel>.ValidationError(
                "Идентификаторът на филма трябва да е положително число.");
        }

        await using var session = await sessionFactory.CreateAsync(cancellationToken);
        var movie = await session.Movies.FindAsync(movieId, cancellationToken);

        if (movie is null)
        {
            return Result<MovieDetailsViewModel>.NotFound("Филмът не е намерен.");
        }

        var genres = movie.MovieGenres
            .OrderBy(link => link.Genre.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(link => link.GenreId)
            .Select(link => new MovieLookupViewModel(link.GenreId, link.Genre.Name))
            .ToArray();

        var languages = movie.MovieLanguages
            .OrderBy(link => link.Language.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(link => link.LanguageId)
            .Select(link => new MovieLookupViewModel(link.LanguageId, link.Language.Name))
            .ToArray();

        return Result<MovieDetailsViewModel>.Success(new MovieDetailsViewModel(
            movie.Id,
            movie.Title,
            movie.ReleaseYear,
            movie.DurationMinutes,
            movie.Description,
            movie.PosterUrl,
            genres,
            languages));
    }
}
