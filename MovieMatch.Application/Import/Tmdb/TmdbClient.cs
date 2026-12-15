using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using MovieMatch.Application.Common;

namespace MovieMatch.Application.Import.Tmdb;

public sealed class TmdbClient(HttpClient httpClient, ILogger<TmdbClient> logger) : ITmdbClient
{
    private const string Language = "bg-BG";
    private const string FallbackLanguage = "en-US";
    private const string PosterBaseUrl = "https://image.tmdb.org/t/p/w500";
    private const int MaxSearchResults = 20;

    private const string UnavailableMessage = "TMDB не отговаря в момента. Опитайте отново след малко.";
    private const string InvalidResponseMessage = "TMDB върна отговор, който не може да бъде прочетен.";
    private const string NotFoundMessage = "TMDB няма филм с този номер.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task<Result<IReadOnlyList<ExternalMovieSummary>>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var url = $"search/movie?query={Uri.EscapeDataString(query.Trim())}"
            + $"&language={Language}&include_adult=false&page=1";

        var (response, error) = await SendAsync<SearchResponse>(url, cancellationToken);

        if (response is null)
        {
            return Fail<IReadOnlyList<ExternalMovieSummary>>(error);
        }

        IReadOnlyList<ExternalMovieSummary> movies = (response.Results ?? [])
            .Where(item => !string.IsNullOrWhiteSpace(item.Title))
            .Take(MaxSearchResults)
            .Select(item => new ExternalMovieSummary(
                item.Id,
                item.Title!,
                ParseYear(item.ReleaseDate),
                BuildPosterUrl(item.PosterPath)))
            .ToList();

        return Result<IReadOnlyList<ExternalMovieSummary>>.Success(movies);
    }

    public async Task<Result<ExternalMovieData>> GetMovieAsync(
        int tmdbId,
        CancellationToken cancellationToken = default)
    {
        var (movie, error) = await SendAsync<MovieResponse>(
            $"movie/{tmdbId}?language={Language}",
            cancellationToken);

        if (movie is null)
        {
            return Fail<ExternalMovieData>(error);
        }

        var description = movie.Overview;

        if (string.IsNullOrWhiteSpace(description))
        {
            var (englishMovie, _) = await SendAsync<MovieResponse>(
                $"movie/{tmdbId}?language={FallbackLanguage}",
                cancellationToken);

            description = englishMovie?.Overview;
        }

        var genreNames = (movie.Genres ?? [])
            .Select(genre => genre.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToList();

        var languageCodes = (movie.SpokenLanguages ?? [])
            .Select(language => language.Code)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code!)
            .Distinct()
            .ToList();

        if (languageCodes.Count == 0 && !string.IsNullOrWhiteSpace(movie.OriginalLanguage))
        {
            languageCodes.Add(movie.OriginalLanguage);
        }

        return Result<ExternalMovieData>.Success(new ExternalMovieData(
            movie.Id,
            string.IsNullOrWhiteSpace(movie.Title) ? null : movie.Title,
            ParseYear(movie.ReleaseDate),
            movie.Runtime is > 0 ? movie.Runtime : null,
            string.IsNullOrWhiteSpace(description) ? null : description,
            BuildPosterUrl(movie.PosterPath),
            genreNames,
            languageCodes));
    }

    private async Task<(T? Data, ResultCode Error)> SendAsync<T>(
        string url,
        CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (null, ResultCode.NotFound);
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("TMDB returned status code {StatusCode}.", (int)response.StatusCode);
                return (null, ResultCode.ExternalUnavailable);
            }

            var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);

            if (data is null)
            {
                logger.LogWarning("TMDB returned an empty response.");
                return (null, ResultCode.InvalidExternalResponse);
            }

            return (data, ResultCode.Success);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "TMDB returned invalid JSON.");
            return (null, ResultCode.InvalidExternalResponse);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "TMDB request failed.");
            return (null, ResultCode.ExternalUnavailable);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("TMDB request timed out.");
            return (null, ResultCode.ExternalUnavailable);
        }
    }

    private static Result<T> Fail<T>(ResultCode error) => error switch
    {
        ResultCode.NotFound => Result<T>.NotFound(NotFoundMessage),
        ResultCode.InvalidExternalResponse => Result<T>.InvalidExternalResponse(InvalidResponseMessage),
        _ => Result<T>.ExternalUnavailable(UnavailableMessage)
    };

    private static int? ParseYear(string? releaseDate) =>
        releaseDate is { Length: >= 4 } && int.TryParse(releaseDate[..4], out var year)
            ? year
            : null;

    private static string? BuildPosterUrl(string? posterPath) =>
        string.IsNullOrWhiteSpace(posterPath) ? null : PosterBaseUrl + posterPath;

    private sealed record SearchResponse(List<SearchItem>? Results);

    private sealed record SearchItem(int Id, string? Title, string? ReleaseDate, string? PosterPath);

    private sealed record MovieResponse(
        int Id,
        string? Title,
        string? ReleaseDate,
        int? Runtime,
        string? Overview,
        string? PosterPath,
        List<GenreItem>? Genres,
        List<LanguageItem>? SpokenLanguages,
        string? OriginalLanguage);

    private sealed record GenreItem(string? Name);

    private sealed record LanguageItem([property: JsonPropertyName("iso_639_1")] string? Code);
}