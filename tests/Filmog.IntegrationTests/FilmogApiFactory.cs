using Filmog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Filmog.IntegrationTests;

/// <summary>
/// Sobe a API em memória apontando para o banco filmog_test (no container do Compose)
/// e aplica as migrations uma vez antes dos testes que a compartilham.
/// </summary>
public class FilmogApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestConnectionString =
        "Host=localhost;Port=5432;Database=filmog_test;Username=postgres;Password=postgres";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Filmog", TestConnectionString);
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
    public new async Task DisposeAsync() => await base.DisposeAsync();
}
