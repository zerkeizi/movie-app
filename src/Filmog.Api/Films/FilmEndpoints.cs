using Filmog.Domain.Films;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Filmog.Api.Films;

public static class FilmEndpoints
{
    public const int MaxQueryLength = 100;
    public const int MaxPage = 500; // limite do catálogo atual (TMDB)

    public static IEndpointRouteBuilder MapFilmEndpoints(this IEndpointRouteBuilder app)
    {
        // Públicos: no v1 tudo pode ser visto sem login.
        var group = app.MapGroup("/films").WithTags("Films");

        group.MapGet("/search", Search);
        group.MapGet("/{catalogId}", GetByCatalogId);

        return app;
    }

    // query e page vêm da query string (?query=alien&page=2); CancellationToken é o da requisição:
    // se o usuário desistir (fechar a aba), a chamada ao catálogo é cancelada junto.
    private static async Task<Results<Ok<FilmSearchResponse>, ValidationProblem>> Search(
        string? query,
        int? page,
        IFilmCatalog catalog,
        CancellationToken cancellationToken)
    {
        var trimmedQuery = query?.Trim() ?? string.Empty;
        var requestedPage = page ?? 1;

        var errors = new Dictionary<string, string[]>();
        if (trimmedQuery.Length is 0 or > MaxQueryLength)
        {
            errors["query"] = [$"Informe um termo de busca de 1 a {MaxQueryLength} caracteres."];
        }
        if (requestedPage is < 1 or > MaxPage)
        {
            errors["page"] = [$"A página deve estar entre 1 e {MaxPage}."];
        }
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var result = await catalog.SearchAsync(trimmedQuery, requestedPage, cancellationToken);

        return TypedResults.Ok(new FilmSearchResponse(
            result.Results
                .Select(film => new FilmSummaryResponse(
                    film.CatalogId, film.Title, film.OriginalTitle, film.ReleaseYear, film.PosterUrl))
                .ToList(),
            result.Page,
            result.TotalPages,
            result.TotalResults));
    }

    private static async Task<Results<Ok<FilmDetailsResponse>, NotFound>> GetByCatalogId(
        string catalogId,
        IFilmCatalog catalog,
        CancellationToken cancellationToken)
    {
        var film = await catalog.GetAsync(catalogId, cancellationToken);
        if (film is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(new FilmDetailsResponse(
            film.CatalogId,
            film.Title,
            film.OriginalTitle,
            film.ReleaseYear,
            film.PosterUrl,
            film.Overview,
            film.RuntimeMinutes,
            film.Genres));
    }
}
