using MovieMatch.Data.Entities;

namespace MovieMatch.Data.Repositories;

public interface IMovieRepository
{
    Task<MovieDataPage> SearchAsync(MovieFilter filter, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MovieRecommendationData>> GetRecommendationCandidatesAsync(
        string userId,
        RecommendationFilter filter,
        CancellationToken cancellationToken = default);

    Task<Movie?> FindAsync(int movieId, CancellationToken cancellationToken = default);

    void Add(Movie movie);
    Task<bool> DeleteAsync(int movieId, CancellationToken cancellationToken = default);
    Task<Movie?> FindForUpdateAsync(int movieId, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(int movieId, CancellationToken cancellationToken = default);

    Task<MoviePublicFeedbackData?> GetPublicFeedbackAsync(
        int movieId,
        CancellationToken cancellationToken = default);

    Task<MoviePersonalDetailsData?> GetPersonalDetailsAsync(
        int movieId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> HasUserDataAsync(
        int movieId,
        CancellationToken cancellationToken = default);

    void Remove(Movie movie);

}
