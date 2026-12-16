// ВРЕМЕННО. Пълни ПРАЗНАТА база с примерни жанрове, езици и филми, за да има какво да се види
// в каталога, докато администрацията и импортът (Член 3) не са свързани с базата.
//
// Кога работи: при стартиране на сайта, само в Development (F5 във Visual Studio)
// и само ако в таблицата Movies няма НИТО ЕДИН филм. Ако вече има филми, не прави нищо.
// Не пипа потребители, оценки, ревюта и списъци.
//
// Когато вече има истински начин за добавяне на филми, изтрий този файл и реда за него
// в TemporaryServiceRegistration.cs (или цялата папка Temporary).

using Microsoft.EntityFrameworkCore;
using MovieMatch.Data;
using DbGenre = MovieMatch.Data.Entities.Genre;
using DbLanguage = MovieMatch.Data.Entities.Language;
using DbMovie = MovieMatch.Data.Entities.Movie;
using DbMovieGenre = MovieMatch.Data.Entities.MovieGenre;
using DbMovieLanguage = MovieMatch.Data.Entities.MovieLanguage;

namespace MovieMatch.Web.Temporary;

internal sealed class SampleDatabaseSeeder(
    IDbContextFactory<ApplicationDbContext> contextFactory,
    IHostEnvironment environment,
    ILogger<SampleDatabaseSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
            return;

        try
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

            if (await db.Movies.AnyAsync(cancellationToken))
                return; // в базата вече има филми — не пипаме нищо

            // 1. Жанрове: ползваме съществуващите със същото име, добавяме само липсващите.
            var genresByName = new Dictionary<string, DbGenre>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var genre in await db.Genres.ToListAsync(cancellationToken))
                genresByName.TryAdd(genre.Name, genre);

            foreach (var sample in SampleData.Genres)
            {
                if (!genresByName.ContainsKey(sample.Name))
                {
                    var genre = new DbGenre { Name = sample.Name };
                    db.Genres.Add(genre);
                    genresByName[sample.Name] = genre;
                }
            }

            // 2. Езици: същото.
            var languagesByName = new Dictionary<string, DbLanguage>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var language in await db.Languages.ToListAsync(cancellationToken))
                languagesByName.TryAdd(language.Name, language);

            foreach (var sample in SampleData.Languages)
            {
                if (!languagesByName.ContainsKey(sample.Name))
                {
                    var language = new DbLanguage { Name = sample.Name };
                    db.Languages.Add(language);
                    languagesByName[sample.Name] = language;
                }
            }

            // 3. Филми с техните жанрове и езици. Без оценки — средната оценка идва само от истински потребители.
            foreach (var sample in SampleData.Movies)
            {
                var movie = new DbMovie
                {
                    Title = sample.Title,
                    ReleaseYear = sample.ReleaseYear,
                    DurationMinutes = sample.Duration,
                    Description = SampleData.Descriptions.GetValueOrDefault(sample.Id),
                    TmdbId = SampleData.TmdbIds.TryGetValue(sample.Id, out var tmdbId) ? tmdbId : null
                };

                foreach (int genreId in sample.GenreIds)
                {
                    string name = SampleData.Genres.First(g => g.Id == genreId).Name;
                    movie.MovieGenres.Add(new DbMovieGenre { Genre = genresByName[name] });
                }

                foreach (int languageId in sample.LanguageIds)
                {
                    string name = SampleData.Languages.First(l => l.Id == languageId).Name;
                    movie.MovieLanguages.Add(new DbMovieLanguage { Language = languagesByName[name] });
                }

                db.Movies.Add(movie);
            }

            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("ВРЕМЕННО: в празната база са добавени {Count} примерни филма.", SampleData.Movies.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Например базата още не е създадена (не е пуснат Update-Database). Сайтът пак тръгва.
            logger.LogWarning(ex, "ВРЕМЕННО: примерните филми не можаха да се добавят в базата.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
