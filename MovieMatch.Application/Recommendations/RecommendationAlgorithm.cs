namespace MovieMatch.Application.Recommendations;

public static class RecommendationAlgorithm
{
    public static RecommendationRanking Rank(
        IEnumerable<int> favoriteGenreIds,
        IEnumerable<RecommendationRating> ratings,
        IEnumerable<RecommendationCandidate> candidates)
    {
        var favorites = favoriteGenreIds.ToHashSet();
        var weights = favorites.ToDictionary(genreId => genreId, _ => 2L);

        foreach (var rating in ratings)
        {
            var points = rating.Value switch
            {
                4 => 1,
                5 => 2,
                _ => 0
            };

            if (points == 0)
            {
                continue;
            }

            foreach (var genreId in rating.GenreIds.Distinct())
            {
                weights[genreId] = weights.GetValueOrDefault(genreId) + points;
            }
        }

        if (weights.Count == 0)
        {
            return new RecommendationRanking(RecommendationState.NoPreferences, []);
        }

        var maxWeight = weights.Values.Max();
        var ranked = new List<RankedRecommendation>();
        foreach (var candidate in candidates)
        {
            var genres = candidate.Genres.DistinctBy(genre => genre.Id).ToArray();
            var matches = genres
                .Select(genre => new { Genre = genre, Weight = weights.GetValueOrDefault(genre.Id) })
                .Where(match => match.Weight > 0)
                .ToArray();

            if (matches.Length == 0)
            {
                continue;
            }

            var score = matches.Sum(match => match.Weight) / (genres.Length * (double)maxWeight);
            var reasons = matches
                .OrderByDescending(match => match.Weight)
                .ThenBy(match => match.Genre.Id)
                .Take(2)
                .Select(match => favorites.Contains(match.Genre.Id)
                    ? $"{match.Genre.Name} е сред любимите ви жанрове"
                    : $"Харесали сте филми от жанра {match.Genre.Name}");

            ranked.Add(new RankedRecommendation(candidate.MovieId, score, string.Join(". ", reasons) + "."));
        }

        return ranked.Count == 0
            ? new RecommendationRanking(RecommendationState.NoMatches, [])
            : new RecommendationRanking(
                RecommendationState.Ready,
                ranked.OrderByDescending(item => item.Score).ThenBy(item => item.MovieId).ToArray());
    }
}
