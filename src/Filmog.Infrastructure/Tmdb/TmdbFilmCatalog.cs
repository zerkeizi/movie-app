using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Filmog.Domain.Films;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;

namespace Filmog.Infrastructure.Tmdb;

/// <summary>
/// Adaptador da porta <see cref="IFilmCatalog"/> para a TMDB. Tudo o que é específico da TMDB
/// (URLs, ids numéricos, formato do JSON, CDN de imagens) fica aqui dentro; para fora saem só os
/// tipos Catalog* do Domain. O HttpClient recebido já vem configurado pela DI (URL base, token,
/// retentativas e timeouts).
/// </summary>
public sealed class TmdbFilmCatalog(
    HttpClient httpClient, IOptions<TmdbOptions> options, ILogger<TmdbFilmCatalog> logger) : IFilmCatalog
{
    private const string Language = "pt-BR";

    // "original_title" -> OriginalTitle sem precisar de [JsonPropertyName] em cada propriedade.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private readonly TmdbOptions _options = options.Value;

    public async Task<CatalogSearchPage> SearchAsync(string query, int page, CancellationToken cancellationToken)
    {
        var url = $"search/movie?query={Uri.EscapeDataString(query)}&page={page}&language={Language}&include_adult=false";

        using var response = await SendGetAsync(url, cancellationToken);
        ThrowIfFailed(response);

        var body = await ReadAsync<SearchResponseDto>(response, cancellationToken);

        return new CatalogSearchPage(
            body.Results.Select(movie => new CatalogFilmSummary(
                ToCatalogId(movie.Id),
                movie.Title,
                movie.OriginalTitle,
                ParseYear(movie.ReleaseDate),
                _options.PosterUrl(movie.PosterPath)))
                .ToList(),
            body.Page,
            body.TotalPages,
            body.TotalResults);
    }

    public async Task<CatalogFilm?> GetAsync(string catalogId, CancellationToken cancellationToken)
    {
        // Os ids da TMDB são inteiros positivos. Qualquer outra coisa não existe lá: nem precisa perguntar.
        if (!int.TryParse(catalogId, NumberStyles.None, CultureInfo.InvariantCulture, out var tmdbId) || tmdbId <= 0)
        {
            return null;
        }

        using var response = await SendGetAsync($"movie/{tmdbId}?language={Language}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        ThrowIfFailed(response);

        var movie = await ReadAsync<MovieDetailsDto>(response, cancellationToken);

        return new CatalogFilm(
            ToCatalogId(movie.Id),
            EmptyToNull(movie.ImdbId),
            movie.Title,
            movie.OriginalTitle,
            ParseYear(movie.ReleaseDate),
            _options.PosterUrl(movie.PosterPath),
            EmptyToNull(movie.Overview),
            movie.Runtime is > 0 ? movie.Runtime : null, // a TMDB usa 0 para "desconhecido"
            movie.Genres?.Select(genre => genre.Name).ToList() ?? []);
    }

    private async Task<HttpResponseMessage> SendGetAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.GetAsync(url, cancellationToken);
        }
        // HttpRequestException: falha de rede. ExecutionRejectedException (Polly): timeout ou circuito aberto.
        // Cancelamento pelo próprio cliente (aba fechada) NÃO entra aqui: deve propagar normalmente.
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException)
        {
            throw new CatalogUnavailableException("Não foi possível falar com a TMDB.", exception);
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
            // Para nós, isso é erro de configuração; para quem chamou, o catálogo está indisponível.
            logger.LogError("A TMDB recusou o token de acesso (401). Verifique a configuração Tmdb:AccessToken.");
        }

        throw new CatalogUnavailableException($"A TMDB respondeu {(int)response.StatusCode}.");
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
            ?? throw new CatalogUnavailableException("A TMDB respondeu sem conteúdo.");

    private static string ToCatalogId(int tmdbId) => tmdbId.ToString(CultureInfo.InvariantCulture);

    private static int? ParseYear(string? releaseDate) =>
        DateOnly.TryParseExact(releaseDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.Year
            : null;

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
