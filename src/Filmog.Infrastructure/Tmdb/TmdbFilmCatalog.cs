using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Polly;

namespace Filmog.Infrastructure.Tmdb;

/// <summary>
/// Typed HttpClient da TMDB. O HttpClient recebido já vem configurado pela DI (URL base, token,
/// retentativas e timeouts) — esta classe só sabe montar as chamadas e traduzir as respostas.
/// </summary>
public sealed class TmdbClient(HttpClient httpClient, ILogger<TmdbClient> logger)
{
    private const string Language = "pt-BR";

    // "original_title" -> OriginalTitle sem precisar de [JsonPropertyName] em cada propriedade.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public async Task<TmdbSearchPage> SearchMoviesAsync(string query, int page, CancellationToken cancellationToken)
    {
        var url = $"search/movie?query={Uri.EscapeDataString(query)}&page={page}&language={Language}&include_adult=false";

        using var response = await GetAsync(url, cancellationToken);
        ThrowIfFailed(response);

        var body = await ReadAsync<SearchResponseDto>(response, cancellationToken);

        return new TmdbSearchPage(
            body.Results.Select(movie => new TmdbMovieSummary(
                movie.Id, movie.Title, movie.OriginalTitle, ParseYear(movie.ReleaseDate), EmptyToNull(movie.PosterPath)))
                .ToList(),
            body.Page,
            body.TotalPages,
            body.TotalResults);
    }

    /// <returns>Os detalhes do filme, ou <c>null</c> se a TMDB não o conhece.</returns>
    public async Task<TmdbMovieDetails?> GetMovieAsync(int tmdbId, CancellationToken cancellationToken)
    {
        using var response = await GetAsync($"movie/{tmdbId}?language={Language}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        ThrowIfFailed(response);

        var movie = await ReadAsync<MovieDetailsDto>(response, cancellationToken);

        return new TmdbMovieDetails(
            movie.Id,
            movie.Title,
            movie.OriginalTitle,
            ParseYear(movie.ReleaseDate),
            EmptyToNull(movie.PosterPath),
            EmptyToNull(movie.Overview),
            movie.Runtime is > 0 ? movie.Runtime : null, // a TMDB usa 0 para "desconhecido"
            movie.Genres?.Select(genre => genre.Name).ToList() ?? []);
    }

    private async Task<HttpResponseMessage> GetAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.GetAsync(url, cancellationToken);
        }
        // HttpRequestException: falha de rede. ExecutionRejectedException (Polly): timeout ou circuito aberto.
        // Cancelamento pelo próprio cliente (aba fechada) NÃO entra aqui: deve propagar normalmente.
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException)
        {
            throw new TmdbUnavailableException("Não foi possível falar com a TMDB.", exception);
        }
    }

    private void ThrowIfFailed(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Para nós, isso é erro de configuração; para quem chamou, a TMDB está indisponível.
            logger.LogError("A TMDB recusou o token de acesso (401). Verifique a configuração Tmdb:AccessToken.");
        }

        throw new TmdbUnavailableException($"A TMDB respondeu {(int)response.StatusCode}.");
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
            ?? throw new TmdbUnavailableException("A TMDB respondeu sem conteúdo.");

    private static int? ParseYear(string? releaseDate) =>
        DateOnly.TryParseExact(releaseDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.Year
            : null;

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
