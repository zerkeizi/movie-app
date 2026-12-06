using System.Net;
using System.Net.Http.Json;
using Filmog.Domain.Films;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Filmog.IntegrationTests.Films;

[Collection(ApiCollection.Name)]
public class FilmEndpointsTests
{
    private readonly FilmogApiFactory _factory;
    private readonly WireMockServer _tmdb;

    // O xUnit cria uma instância nova da classe para cada teste: o construtor é o "beforeEach".
    public FilmEndpointsTests(FilmogApiFactory factory)
    {
        _factory = factory;
        _tmdb = factory.Tmdb;
        _tmdb.Reset(); // apaga as respostas e o histórico de chamadas do teste anterior
    }

    private static readonly object AlienSearchJson = new
    {
        page = 1,
        total_pages = 1,
        total_results = 2,
        results = new object[]
        {
            new { id = 348, title = "Alien, o Oitavo Passageiro", original_title = "Alien", release_date = "1979-05-25", poster_path = "/alien.jpg" },
            new { id = 999, title = "Filme Sem Data", original_title = "Undated", release_date = "", poster_path = (string?)null },
        },
    };

    private static readonly object AlienDetailsJson = new
    {
        id = 348,
        imdb_id = "tt0078748",
        title = "Alien, o Oitavo Passageiro",
        original_title = "Alien",
        release_date = "1979-05-25",
        poster_path = "/alien.jpg",
        overview = "A tripulação da nave Nostromo...",
        runtime = 117,
        genres = new[] { new { id = 27, name = "Terror" }, new { id = 878, name = "Ficção científica" } },
    };

    private static IRequestBuilder SearchRequest() =>
        Request.Create().WithPath("/search/movie").UsingGet();

    private static IResponseBuilder Json(object body) =>
        Response.Create().WithStatusCode(200).WithBodyAsJson(body);

    [Fact]
    public async Task Search_maps_tmdb_results_and_sends_token_language_and_query()
    {
        // Só responde se a requisição vier com o token, o idioma e a query certos.
        _tmdb.Given(SearchRequest()
                .WithHeader("Authorization", $"Bearer {FilmogApiFactory.TmdbTestToken}")
                .WithParam("language", "pt-BR")
                .WithParam("query", "alien")
                .WithParam("page", "1"))
            .RespondWith(Json(AlienSearchJson));

        var response = await _factory.CreateClient().GetFromJsonAsync<SearchDto>("/films/search?query=alien");

        Assert.NotNull(response);
        Assert.Equal(2, response.TotalResults);
        var alien = response.Results[0];
        Assert.Equal("348", alien.CatalogId);
        Assert.Equal("Alien, o Oitavo Passageiro", alien.Title);
        Assert.Equal("Alien", alien.OriginalTitle);
        Assert.Equal(1979, alien.ReleaseYear);
        Assert.Equal("https://image.tmdb.org/t/p/w342/alien.jpg", alien.PosterUrl);
    }

    [Fact]
    public async Task Search_maps_missing_release_date_and_poster_to_null()
    {
        _tmdb.Given(SearchRequest()).RespondWith(Json(AlienSearchJson));

        var response = await _factory.CreateClient().GetFromJsonAsync<SearchDto>("/films/search?query=alien");

        var undated = response!.Results[1];
        Assert.Null(undated.ReleaseYear);
        Assert.Null(undated.PosterUrl);
    }

    [Theory]
    [InlineData("/films/search")]
    [InlineData("/films/search?query=%20%20")]
    [InlineData("/films/search?query=alien&page=0")]
    [InlineData("/films/search?query=alien&page=501")]
    public async Task Search_with_invalid_parameters_returns_400_without_calling_tmdb(string url)
    {
        var response = await _factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_tmdb.LogEntries);
    }

    [Fact]
    public async Task Search_with_too_long_query_returns_400()
    {
        var response = await _factory.CreateClient().GetAsync($"/films/search?query={new string('a', 101)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_tmdb.LogEntries);
    }

    [Fact]
    public async Task Details_maps_overview_runtime_and_genres()
    {
        _tmdb.Given(Request.Create().WithPath("/movie/348").UsingGet().WithParam("language", "pt-BR"))
            .RespondWith(Json(AlienDetailsJson));

        var film = await _factory.CreateClient().GetFromJsonAsync<DetailsDto>("/films/348");

        Assert.NotNull(film);
        Assert.Equal("Alien, o Oitavo Passageiro", film.Title);
        Assert.Equal(117, film.RuntimeMinutes);
        Assert.Equal(["Terror", "Ficção científica"], film.Genres);
        Assert.StartsWith("A tripulação", film.Overview);
    }

    [Fact]
    public async Task Details_of_unknown_film_returns_404()
    {
        _tmdb.Given(Request.Create().WithPath("/movie/123456789").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(404));

        var response = await _factory.CreateClient().GetAsync("/films/123456789");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("tt0078748")] // id de outro catálogo
    [InlineData("-5")]
    public async Task Details_with_id_unknown_to_tmdb_returns_404_without_calling_it(string catalogId)
    {
        var response = await _factory.CreateClient().GetAsync($"/films/{catalogId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_tmdb.LogEntries);
    }

    [Fact]
    public async Task Catalog_port_is_served_by_the_tmdb_adapter()
    {
        _tmdb.Given(Request.Create().WithPath("/movie/348").UsingGet()).RespondWith(Json(AlienDetailsJson));

        // Pedimos a PORTA ao container de DI, como a etapa 7 vai fazer; quem responde é o adaptador da TMDB.
        await using var scope = _factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<IFilmCatalog>();
        var film = await catalog.GetAsync("348", CancellationToken.None);

        Assert.NotNull(film);
        Assert.Equal("348", film.CatalogId);
        Assert.Equal("tt0078748", film.ImdbId);
        Assert.Equal("https://image.tmdb.org/t/p/w342/alien.jpg", film.PosterUrl);
    }

    [Fact]
    public async Task Search_recovers_when_tmdb_fails_once()
    {
        // Cenário com estado: a 1ª chamada falha e muda o estado; a 2ª (o retry) responde normalmente.
        _tmdb.Given(SearchRequest()).InScenario("instavel").WillSetStateTo("recuperada")
            .RespondWith(Response.Create().WithStatusCode(500));
        _tmdb.Given(SearchRequest()).InScenario("instavel").WhenStateIs("recuperada")
            .RespondWith(Json(AlienSearchJson));

        var response = await _factory.CreateClient().GetAsync("/films/search?query=alien");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, _tmdb.LogEntries.Count()); // falhou + retry
    }

    [Fact]
    public async Task Search_returns_503_when_tmdb_keeps_failing()
    {
        _tmdb.Given(SearchRequest()).RespondWith(Response.Create().WithStatusCode(500));

        var response = await _factory.CreateClient().GetAsync("/films/search?query=alien");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(4, _tmdb.LogEntries.Count()); // 1 tentativa + 3 retentativas (padrão)
    }

    [Fact]
    public async Task Search_returns_503_when_tmdb_is_too_slow()
    {
        // Atraso maior que o timeout por tentativa configurado nos testes (200 ms).
        var tmdbDelay = TimeSpan.FromMilliseconds(500);
        _tmdb.Given(SearchRequest()).RespondWith(Json(AlienSearchJson).WithDelay(tmdbDelay));

        var response = await _factory.CreateClient().GetAsync("/films/search?query=alien");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

        // Nossa API desistiu, mas o WireMock continua "respondendo" e só registra cada chamada no
        // histórico quando termina. Sem esta espera, esses registros atrasados apareceriam no
        // próximo teste (depois do Reset) e quebrariam os que conferem "a TMDB não foi chamada".
        await Task.Delay(tmdbDelay + TimeSpan.FromMilliseconds(200));
    }

    private sealed record SummaryDto(string CatalogId, string Title, string OriginalTitle, int? ReleaseYear, string? PosterUrl);

    private sealed record SearchDto(List<SummaryDto> Results, int Page, int TotalPages, int TotalResults);

    private sealed record DetailsDto(
        string CatalogId, string Title, string OriginalTitle, int? ReleaseYear, string? PosterUrl,
        string? Overview, int? RuntimeMinutes, List<string> Genres);
}
