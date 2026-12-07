using System.Security.Claims;
using Filmog.Api.Auth;
using Filmog.Api.Common;
using Filmog.Api.Diary;
using Filmog.Api.Users;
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

        // Os dados do Filmog na página do filme. Ficam separados dos detalhes do Catalog: se a TMDB
        // cair, estes continuam respondendo (não consultam o Catalog).
        group.MapGet("/{catalogId}/my-entries", GetMyEntries).RequireAuthorization();
        group.MapGet("/{catalogId}/following-watched", GetFollowingWhoWatched).RequireAuthorization();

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

    /// <summary>Meus registros do filme (se houver algum, o front mostra "Rewatch") e minha nota atual.</summary>
    private static async Task<Ok<MyFilmEntriesResponse>> GetMyEntries(
        string catalogId, ClaimsPrincipal principal, DiaryEntryReader reader, CancellationToken cancellationToken) =>
        // Filme que ninguém registrou: { currentRating: null, entries: [] }, e não 404.
        TypedResults.Ok(await reader.GetForUserAndFilmAsync(principal.GetUserId(), catalogId, cancellationToken));

    private static async Task<Results<Ok<PagedResponse<UserSummaryResponse>>, ValidationProblem>> GetFollowingWhoWatched(
        string catalogId,
        [AsParameters] PageQuery page,
        ClaimsPrincipal principal,
        UserSummaryReader reader,
        CancellationToken cancellationToken)
    {
        if (page.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return TypedResults.Ok(
            await reader.GetFollowingWhoWatchedAsync(principal.GetUserId(), catalogId, page, cancellationToken));
    }
}
