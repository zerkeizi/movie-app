using System.Net;

namespace Filmog.IntegrationTests;

[Collection(ApiCollection.Name)]
public class HealthEndpointTests(FilmogApiFactory factory)
{
    [Fact]
    public async Task Get_health_returns_healthy_when_database_is_reachable()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_health_returns_unhealthy_when_database_is_unreachable()
    {
        // Porta 1: nenhum Postgres escutando ali, então a conexão falha.
        var client = factory
            .WithWebHostBuilder(builder => builder.UseSetting(
                "ConnectionStrings:Filmog",
                "Host=localhost;Port=1;Database=filmog_test;Username=postgres;Password=postgres;Timeout=2"))
            .CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }
}
