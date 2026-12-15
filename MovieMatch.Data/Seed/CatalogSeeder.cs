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
    }
}