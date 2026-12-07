using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Filmog.IntegrationTests;

/// <summary>Helpers para cadastrar filmes na TMDB falsa (WireMock) da factory.</summary>
public static class TestCatalog
{
    /// <summary>
    /// Id numérico (o formato da TMDB) e aleatório: o banco filmog_test guarda os Films entre execuções,
    /// então um id repetido faria o Film já existir e o Catalog nem ser consultado.
    /// </summary>
    public static string NewCatalogId() => Random.Shared.Next(1_000_000, int.MaxValue).ToString();

    /// <summary>Faz a TMDB falsa conhecer um filme novo e devolve o catalogId dele.</summary>
    public static string StubFilm(WireMockServer tmdb, string title = "Alien, o Oitavo Passageiro", int releaseYear = 1979)
    {
        var catalogId = NewCatalogId();

        tmdb.Given(Request.Create().WithPath($"/movie/{catalogId}").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                id = int.Parse(catalogId),
                imdb_id = "tt0078748",
                title,
                original_title = title,
                release_date = $"{releaseYear}-05-25",
                poster_path = "/poster.jpg",
                overview = "...",
                runtime = 117,
                genres = Array.Empty<object>(),
            }));

        return catalogId;
    }
}
