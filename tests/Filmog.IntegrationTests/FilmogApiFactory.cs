using Filmog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WireMock.Server;

namespace Filmog.IntegrationTests;

/// <summary>
/// Sobe a API em memória apontando para o banco filmog_test (no container do Compose)
/// e para uma TMDB falsa (WireMock), e aplica as migrations uma vez antes dos testes que a compartilham.
/// </summary>
public class FilmogApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestConnectionString =
        "Host=localhost;Port=5432;Database=filmog_test;Username=postgres;Password=postgres";

    public const string TmdbTestToken = "test-token";

    /// <summary>Servidor HTTP falso numa porta local, no papel da TMDB. Cada teste define as respostas.</summary>
    public WireMockServer Tmdb { get; } = WireMockServer.Start();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Filmog", TestConnectionString);

        builder.UseSetting("Tmdb:BaseUrl", Tmdb.Url + "/");
        builder.UseSetting("Tmdb:AccessToken", TmdbTestToken);

        // Resiliência com tempos curtos: retry sem espera e timeouts pequenos, para os testes não demorarem.
        builder.UseSetting("Tmdb:Resilience:Retry:Delay", "00:00:00.001");
        builder.UseSetting("Tmdb:Resilience:AttemptTimeout:Timeout", "00:00:00.200");
        builder.UseSetting("Tmdb:Resilience:TotalRequestTimeout:Timeout", "00:00:02");
    }

    public async Task InitializeAsync()
    {
        // O DbContext é "scoped": fora de uma requisição HTTP, criamos um escopo manualmente.
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FilmogDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    // "new" porque WebApplicationFactory já tem um DisposeAsync que devolve ValueTask;
    // o IAsyncLifetime do xUnit v2 pede um que devolva Task.
    public new async Task DisposeAsync()
    {
        Tmdb.Stop();
        await base.DisposeAsync();
    }
}
