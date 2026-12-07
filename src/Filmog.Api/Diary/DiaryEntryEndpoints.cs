using System.Security.Claims;
using Filmog.Api.Auth;
using Filmog.Api.Common;
using Filmog.Api.Films;
using Filmog.Domain.Diary;
using Filmog.Infrastructure.Identity;
using Filmog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Filmog.Api.Diary;

public static class DiaryEntryEndpoints
{
    public static IEndpointRouteBuilder MapDiaryEndpoints(this IEndpointRouteBuilder app)
    {
        var entries = app.MapGroup("/diary-entries").WithTags("Diary");

        // ":guid" = a rota só casa com um Guid válido; "/diary-entries/abc" vira 404 sem chegar no handler.
        entries.MapGet("/{id:guid}", GetEntry).WithName(GetEntryRouteName);
        entries.MapPost("/", CreateEntry).RequireAuthorization();
        entries.MapPut("/{id:guid}", UpdateEntry).RequireAuthorization();
        entries.MapDelete("/{id:guid}", DeleteEntry).RequireAuthorization();

        app.MapGet("/users/{username}/diary", GetUserDiary).WithTags("Diary");

        return app;
    }

    private const string GetEntryRouteName = "GetDiaryEntry";

    private static async Task<Results<Ok<DiaryEntryResponse>, NotFound>> GetEntry(
        Guid id, DiaryEntryReader reader, CancellationToken cancellationToken)
    {
        var entry = await reader.GetAsync(id, cancellationToken);
        return entry is null ? TypedResults.NotFound() : TypedResults.Ok(entry);
    }

    private static async Task<Results<CreatedAtRoute<DiaryEntryResponse>, ValidationProblem, ProblemHttpResult>> CreateEntry(
        CreateDiaryEntryRequest request,
        ClaimsPrincipal principal,
        FilmRegistry films,
        FilmogDbContext dbContext,
        DiaryEntryReader reader,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();

        // Valida o que é do próprio registro ANTES de ir ao Catalog: dado inválido nem gasta uma chamada.
        var (watchDate, rating, review) = ParseDetails(request.WatchDate, request.Rating, request.Review, timeProvider);

        var film = await films.GetOrAddAsync(request.CatalogId, cancellationToken);
        if (film is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["catalogId"] = ["Filme não encontrado no catálogo."],
            });
        }

        if (watchDate == WatchDate.Unknown
            && await HasUndatedEntryAsync(dbContext, userId, film.Id, exceptEntryId: null, cancellationToken))
        {
            return UndatedEntryConflict();
        }

        var entry = DiaryEntry.Create(userId, film.Id, watchDate, rating, review, timeProvider.GetUtcNow());
        dbContext.DiaryEntries.Add(entry);

        if (!await TrySaveAsync(dbContext, cancellationToken))
        {
            return UndatedEntryConflict();
        }

        var response = await reader.GetAsync(entry.Id, cancellationToken);
        // 201 + header Location apontando para GET /diary-entries/{id} (gerado a partir do nome da rota).
        return TypedResults.CreatedAtRoute(response!, GetEntryRouteName, new { id = entry.Id });
    }

    private static async Task<Results<Ok<DiaryEntryResponse>, NotFound, ForbidHttpResult, ProblemHttpResult>> UpdateEntry(
        Guid id,
        UpdateDiaryEntryRequest request,
        ClaimsPrincipal principal,
        FilmogDbContext dbContext,
        DiaryEntryReader reader,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var entry = await dbContext.DiaryEntries.FindAsync([id], cancellationToken);
        if (entry is null)
        {
            return TypedResults.NotFound();
        }

        if (entry.UserId != principal.GetUserId())
        {
            return TypedResults.Forbid(); // vira 403 pelo OnRedirectToAccessDenied do cookie
        }

        var (watchDate, rating, review) = ParseDetails(request.WatchDate, request.Rating, request.Review, timeProvider);

        if (watchDate == WatchDate.Unknown
            && await HasUndatedEntryAsync(dbContext, entry.UserId, entry.FilmId, exceptEntryId: entry.Id, cancellationToken))
        {
            return UndatedEntryConflict();
        }

        // A entidade veio do FindAsync, então o EF a está "rastreando": basta alterá-la e salvar,
        // e ele gera um UPDATE só com as colunas que mudaram.
        entry.Edit(watchDate, rating, review);

        if (!await TrySaveAsync(dbContext, cancellationToken))
        {
            return UndatedEntryConflict();
        }

        return TypedResults.Ok((await reader.GetAsync(entry.Id, cancellationToken))!);
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult>> DeleteEntry(
        Guid id, ClaimsPrincipal principal, FilmogDbContext dbContext, CancellationToken cancellationToken)
    {
        var entry = await dbContext.DiaryEntries.FindAsync([id], cancellationToken);
        if (entry is null)
        {
            return TypedResults.NotFound();
        }

        if (entry.UserId != principal.GetUserId())
        {
            return TypedResults.Forbid();
        }

        // O Film continua: outros registros podem usá-lo (e a FK é Restrict).
        dbContext.DiaryEntries.Remove(entry);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<PagedResponse<DiaryEntryResponse>>, NotFound, ValidationProblem>> GetUserDiary(
        string username,
        [AsParameters] PageQuery page,
        UserManager<User> userManager,
        DiaryEntryReader reader,
        CancellationToken cancellationToken)
    {
        if (page.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await userManager.FindByNameAsync(username);
        if (user is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(await reader.GetDiaryAsync(user.Id, page, cancellationToken));
    }

    // ---------- helpers ----------

    /// <summary>
    /// Converte o que veio no JSON em value objects. Dados inválidos lançam DomainValidationException,
    /// que o DomainValidationExceptionHandler transforma em 400.
    /// </summary>
    private static (WatchDate WatchDate, Rating? Rating, Review? Review) ParseDetails(
        WatchDateDto? watchDate, decimal? stars, string? reviewText, TimeProvider timeProvider)
    {
        var todayUtc = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        return (
            watchDate is null ? WatchDate.Unknown : WatchDate.Create(watchDate.Year, watchDate.Month, watchDate.Day, todayUtc),
            stars is null ? null : Rating.FromStars(stars.Value),
            string.IsNullOrWhiteSpace(reviewText) ? null : Review.Create(reviewText));
    }

    private static Task<bool> HasUndatedEntryAsync(
        FilmogDbContext dbContext, Guid userId, Guid filmId, Guid? exceptEntryId, CancellationToken cancellationToken) =>
        dbContext.DiaryEntries.AnyAsync(
            entry => entry.UserId == userId
                && entry.FilmId == filmId
                && entry.WatchDate.Date == null
                && entry.Id != exceptEntryId,
            cancellationToken);

    /// <returns>false se o banco recusou um segundo registro sem data (corrida entre duas requisições).</returns>
    private static async Task<bool> TrySaveAsync(FilmogDbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation(DatabaseConstraints.UndatedDiaryEntryUnique))
        {
            return false;
        }
    }

    private static ProblemHttpResult UndatedEntryConflict() =>
        TypedResults.Problem(
            title: "Você já tem um registro sem data para este filme.",
            detail: "Edite o registro existente ou informe quando assistiu.",
            statusCode: StatusCodes.Status409Conflict);
}
