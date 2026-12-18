using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Seed;

public static class CatalogSeeder
{
    public static async Task SeedAsync(
        IDbContextFactory<ApplicationDbContext> contextFactory,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var existingLanguages = await context.Languages
            .Select(language => language.Name)
            .ToListAsync(cancellationToken);

        var languageNames = new HashSet<string>(
            existingLanguages,
            StringComparer.CurrentCultureIgnoreCase);

        foreach (var name in CatalogLanguages.Names)
        {
            if (languageNames.Add(name))
            {
                context.Languages.Add(new Language { Name = name });
            }
        }

        var existingGenres = await context.Genres
            .Select(genre => genre.Name)
            .ToListAsync(cancellationToken);

        var genreNames = new HashSet<string>(
            existingGenres,
            StringComparer.CurrentCultureIgnoreCase);

        foreach (var name in CatalogGenres.Names)
        {
            if (genreNames.Add(name))
            {
                context.Genres.Add(new Genre { Name = name });
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        await SeedMoviesAsync(context, cancellationToken);
    }

    private static async Task SeedMoviesAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var existingTmdbIds = await context.Movies
            .Where(movie => movie.TmdbId != null)
            .Select(movie => movie.TmdbId!.Value)
            .ToListAsync(cancellationToken);

        var knownTmdbIds = existingTmdbIds.ToHashSet();

        var genres = await context.Genres.ToListAsync(cancellationToken);
        var languages = await context.Languages.ToListAsync(cancellationToken);

        foreach (var seed in CatalogMovies.All)
        {
            if (!knownTmdbIds.Add(seed.TmdbId))
            {
                continue;
            }

            var movie = new Movie
            {
                Title = seed.Title,
                TmdbId = seed.TmdbId,
                ReleaseYear = seed.ReleaseYear,
                DurationMinutes = seed.DurationMinutes,
                Description = seed.Description,
                PosterUrl = seed.PosterUrl
            };

            foreach (var name in seed.Genres)
            {
                var genre = genres.FirstOrDefault(item =>
                    string.Equals(item.Name, name, StringComparison.CurrentCultureIgnoreCase));

                if (genre is not null)
                {
                    movie.MovieGenres.Add(new MovieGenre { Genre = genre });
                }
            }

            foreach (var name in seed.Languages)
            {
                var language = languages.FirstOrDefault(item =>
                    string.Equals(item.Name, name, StringComparison.CurrentCultureIgnoreCase));

                if (language is not null)
                {
                    movie.MovieLanguages.Add(new MovieLanguage { Language = language });
                }
            }

            if (movie.MovieGenres.Count == 0 || movie.MovieLanguages.Count == 0)
            {
                continue;
            }

            context.Movies.Add(movie);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}