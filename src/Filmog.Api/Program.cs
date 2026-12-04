using Filmog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Registro de serviços no container de injeção de dependência.
builder.Services.AddOpenApi();

// A connection string é lida dentro do lambda (quando o DbContext é criado, não no startup),
// para que a configuração possa ser sobrescrita depois — por exemplo, pelos testes de integração.
builder.Services.AddDbContext<FilmogDbContext>((serviceProvider, options) =>
{
    var connectionString = serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString("Filmog")
        ?? throw new InvalidOperationException("Connection string 'Filmog' não configurada.");

    options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<FilmogDbContext>();

var app = builder.Build();

// Pipeline HTTP: a ordem dos middlewares e endpoints importa.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

app.Run();
