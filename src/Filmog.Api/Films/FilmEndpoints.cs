using Filmog.Infrastructure.Tmdb;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Filmog.Api.Films;

public static class FilmEndpoints
{
    public const int MaxQueryLength = 100;
    public const int MaxPage = 500; // limite da própria TMDB

    public static IEndpointRouteBuilder MapFilmEndpoints(this IEndpointRouteBuilder app)
    {
        // Públicos: no v1 tudo pode ser visto sem login.
        var group = app.MapGroup("/films").WithTags("Films");

        group.MapGet("/search", Search);
        group.MapGet("/{tmdbId:int}", GetByTmdbId); // ":int" = só casa com números

        return app;
    }

    // query e page vêm da query string (?query=alien&page=2); CancellationToken é o da requisição:
    // se o usuário desistir (fechar a aba), a chamada à TMDB é cancelada junto.
    private static async Task<Results<Ok<FilmSearchResponse>, ValidationProblem>> Search(
        string? query,
        int? page,
        TmdbClient tmdb,
        IOptions<TmdbOptions> tmdbOptions,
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

        var result = await tmdb.SearchMoviesAsync(trimmedQuery, requestedPage, cancellationToken);
        var options = tmdbOptions.Value;

        return TypedResults.Ok(new FilmSearchResponse(
            result.Results
                .Select(movie => new FilmSummaryResponse(
                    movie.TmdbId, movie.Title, movie.OriginalTitle, movie.ReleaseYear, options.PosterUrl(movie.PosterPath)))
                .ToList(),
            result.Page,
            result.TotalPages,
            result.TotalResults));
    }

    private static async Task<Results<Ok<FilmDetailsResponse>, NotFound>> GetByTmdbId(
        int tmdbId,
        TmdbClient tmdb,
        IOptions<TmdbOptions> tmdbOptions,
        CancellationToken cancellationToken)
    {
        var movie = await tmdb.GetMovieAsync(tmdbId, cancellationToken);
        if (movie is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(new FilmDetailsResponse(
            movie.TmdbId,
            movie.Title,
            movie.OriginalTitle,
            movie.ReleaseYear,
            tmdbOptions.Value.PosterUrl(movie.PosterPath),
            movie.Overview,
            movie.RuntimeMinutes,
            movie.Genres));
    }
}
