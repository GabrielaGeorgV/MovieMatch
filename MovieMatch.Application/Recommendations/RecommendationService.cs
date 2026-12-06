using System.Data;
using MovieMatch.Application.Common;
using MovieMatch.Application.Interfaces;
using MovieMatch.Application.Movies;
using MovieMatch.Data.Repositories;
using MovieMatch.Data.Sessions;

namespace MovieMatch.Application.Recommendations;

public sealed class RecommendationService(IDataSessionFactory sessionFactory, ICurrentUser currentUser)
    : IRecommendationService
{
    public async Task<Result<RecommendationPageViewModel>> GetAsync(
        RecommendationQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var userId = await currentUser.GetUserIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(userId))
        {
            return Result<RecommendationPageViewModel>.Unauthenticated(
                "Влез в профила си, за да получиш препоръки.");
        }

        if (query.LanguageId is <= 0)
        {
            return Result<RecommendationPageViewModel>.ValidationError(
                "Идентификаторът на езика трябва да е положително число.");
        }

        var maxYear = DateTime.UtcNow.Year + 2;
        if (query.YearFrom is < 1888 || query.YearFrom > maxYear
            || query.YearTo is < 1888 || query.YearTo > maxYear
            || query.YearFrom > query.YearTo)
        {
            return Result<RecommendationPageViewModel>.ValidationError(
                $"Избери валиден период между 1888 и {maxYear} г.");
        }

        if (query.MaxDuration is < 1 or > 600)
        {
            return Result<RecommendationPageViewModel>.ValidationError(
                "Максималната продължителност трябва да е между 1 и 600 минути.");
        }

        var filter = new RecommendationFilter(
            query.LanguageId, query.YearFrom, query.YearTo, query.MaxDuration);

        (IReadOnlyList<int> Favorites, IReadOnlyList<RatedMovieGenresData> Ratings,
            IReadOnlyList<MovieRecommendationData> Candidates) inputs;
        try
        {
            await using var session = await sessionFactory.CreateAsync(cancellationToken);
            inputs = await session.ExecuteInTransactionAsync(
                IsolationLevel.Snapshot,
                async token =>
                {
                    var favorites = await session.Preferences.GetGenreIdsAsync(userId, token);
                    var ratings = await session.Ratings.GetHighRatingsAsync(userId, token);
                    IReadOnlyList<MovieRecommendationData> candidates =
                        favorites.Count == 0 && ratings.All(rating => rating.GenreIds.Count == 0)
                            ? []
                            : await session.Movies.GetRecommendationCandidatesAsync(userId, filter, token);

                    return (favorites, ratings, candidates);
                },
                cancellationToken);
        }
        catch (DataWriteConflictException)
        {
            return Result<RecommendationPageViewModel>.Conflict(
                "Препоръките не можаха да се заредят. Опитай отново.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var ranking = RecommendationAlgorithm.Rank(
            inputs.Favorites,
            inputs.Ratings.Select(rating => new RecommendationRating(rating.Value, rating.GenreIds)),
            inputs.Candidates.Select(movie => new RecommendationCandidate(
                movie.Id,
                movie.Genres.Select(genre => new MovieLookupViewModel(genre.Id, genre.Name)).ToArray())));

        var moviesById = inputs.Candidates.ToDictionary(movie => movie.Id);
        var items = ranking.Items.Select(item =>
        {
            var movie = moviesById[item.MovieId];
            var card = new MovieCardViewModel(
                movie.Id,
                movie.Title,
                movie.ReleaseYear,
                movie.DurationMinutes,
                movie.Genres.Select(genre => genre.Name).ToArray(),
                movie.PosterUrl,
                movie.AverageRating);

            return new RecommendationViewModel(card, item.Score, item.Explanation)
            {
                MyListType = movie.MyListType
            };
        }).ToArray();

        return Result<RecommendationPageViewModel>.Success(
            new RecommendationPageViewModel(ranking.State, items));
    }
}
