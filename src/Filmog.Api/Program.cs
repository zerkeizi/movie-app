using Filmog.Api.Auth;
using Filmog.Api.Diary;
using Filmog.Api.Errors;
using Filmog.Api.Feed;
using Filmog.Api.Films;
using Filmog.Api.Social;
using Filmog.Api.Users;
using Filmog.Domain.Films;
using Filmog.Infrastructure.Identity;
using Filmog.Infrastructure.Persistence;
using Filmog.Infrastructure.Tmdb;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Serviços (container de injeção de dependência) ----------

builder.Services.AddOpenApi();

// Erros no formato ProblemDetails (RFC 9457). Os handlers são tentados na ordem de registro;
// o primeiro que retornar true trata a exceção. O que nenhum tratar vira 500.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainValidationExceptionHandler>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddExceptionHandler<CatalogUnavailableExceptionHandler>();

// JSON com campo obrigatório ausente ou null (num tipo não-nulo) é rejeitado, em vez de chegar null no endpoint.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

// Requisição malformada vira BadHttpRequestException em TODOS os ambientes (o padrão é só em dev),
// para que o BadRequestExceptionHandler responda sempre com o mesmo formato.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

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

// Identity "core": UserManager + SignInManager, sem UI e sem roles.
builder.Services
    .AddIdentityCore<User>(options =>
    {
        options.User.RequireUniqueEmail = true;
        // Segunda barreira; a regra completa do username está no value object Username.
        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyz0123456789_";
    })
    .AddEntityFrameworkStores<FilmogDbContext>()
    .AddSignInManager();

builder.Services
    .AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "filmog_session";
    options.Cookie.HttpOnly = true;                 // o JavaScript não consegue ler o cookie
    options.Cookie.SameSite = SameSiteMode.Lax;     // não é enviado em POSTs vindos de outros sites (CSRF)
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest          // em dev rodamos em http
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;               // cada uso renova o prazo

    // O padrão do Identity é redirecionar para uma página de login (sites MVC).
    // Uma API deve responder com o status HTTP.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization();

// Relógio injetável: os endpoints pedem TimeProvider em vez de chamar DateTimeOffset.UtcNow,
// o que permite controlar "agora" nos testes.
builder.Services.AddSingleton(TimeProvider.System);

// ---------- Catálogo de filmes (hoje, a TMDB) ----------

// Options pattern: a seção "Tmdb" vira um TmdbOptions validado. Se faltar algo (ex.: o token),
// a aplicação não sobe — melhor falhar no deploy do que na primeira busca de um usuário.
builder.Services.AddOptions<TmdbOptions>()
    .BindConfiguration(TmdbOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Raiz de composição: o ÚNICO lugar que sabe que o IFilmCatalog é a TMDB. Trocar de fornecedor
// = escrever outro adaptador e mudar esta linha (ADR 0006).
// Typed client: o IHttpClientFactory cria e recicla os HttpClient (nunca "new HttpClient()" por chamada).
builder.Services.AddHttpClient<IFilmCatalog, TmdbFilmCatalog>((serviceProvider, client) =>
    {
        var options = serviceProvider.GetRequiredService<IOptions<TmdbOptions>>().Value;
        client.BaseAddress = options.BaseUrl;
        client.DefaultRequestHeaders.Authorization = new("Bearer", options.AccessToken);
    })
    // Retentativas com backoff exponencial + jitter, timeout por tentativa, timeout total e circuit breaker.
    // Os tempos vêm da configuração (Tmdb:Resilience) para que os testes usem valores curtos.
    .AddStandardResilienceHandler(builder.Configuration.GetSection("Tmdb:Resilience"));

// ---------- Serviços da aplicação ----------

// Scoped = uma instância por requisição, o mesmo tempo de vida do DbContext que eles recebem.
// (Um singleton guardaria um DbContext para sempre e o compartilharia entre requisições: bug.)
builder.Services.AddScoped<FilmRegistry>();
builder.Services.AddScoped<DiaryEntryReader>();
builder.Services.AddScoped<UserSummaryReader>();

var app = builder.Build();

// ---------- Pipeline HTTP (a ordem importa) ----------

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication(); // lê o cookie e preenche o usuário da requisição
app.UseAuthorization();  // aplica o RequireAuthorization() dos endpoints

app.MapHealthChecks("/health");
app.MapAuthEndpoints();
app.MapFollowEndpoints();
app.MapFilmEndpoints();
app.MapDiaryEndpoints();
app.MapUserEndpoints();
app.MapFeedEndpoints();

app.Run();
