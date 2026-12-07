using System.Security.Claims;
using Filmog.Api.Auth;
using Filmog.Api.Common;
using Filmog.Domain.Users;
using Filmog.Infrastructure.Identity;
using Filmog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Filmog.Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        // Todos públicos: o login, se houver, só preenche o "isFollowing".
        var users = app.MapGroup("/users").WithTags("Users");

        // A busca é um filtro na coleção (/users?query=), e não /users/search: uma rota literal
        // "search" ganharia de "{username}" e deixaria inacessível o perfil de quem se chamasse "search".
        users.MapGet("/", SearchUsers);
        users.MapGet("/{username}", GetProfile);
        users.MapGet("/{username}/followers", GetFollowers);
        users.MapGet("/{username}/following", GetFollowing);

        return app;
    }

    private static async Task<Results<Ok<UserProfileResponse>, NotFound>> GetProfile(
        string username,
        ClaimsPrincipal principal,
        UserManager<User> userManager,
        FilmogDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(username);
        if (user is null)
        {
            return TypedResults.NotFound();
        }

        // Intervalo [1º/jan, 1º/jan do ano seguinte): o Postgres pode usar índice numa comparação
        // direta com a coluna, mas não numa função aplicada a ela (EXTRACT(year FROM watched_on)).
        var startOfYear = new DateOnly(timeProvider.GetUtcNow().Year, 1, 1);
        var startOfNextYear = startOfYear.AddYears(1);

        var entries = dbContext.DiaryEntries.Where(entry => entry.UserId == user.Id);

        // As consultas são feitas uma de cada vez, de propósito: um DbContext não aceita duas
        // consultas simultâneas (Task.WhenAll aqui lançaria InvalidOperationException).
        var filmsCount = await entries
            .Select(entry => entry.FilmId).Distinct().CountAsync(cancellationToken); // COUNT(DISTINCT film_id)

        var filmsThisYearCount = await entries
            .Where(entry => entry.WatchDate.Date >= startOfYear && entry.WatchDate.Date < startOfNextYear)
            .Select(entry => entry.FilmId).Distinct().CountAsync(cancellationToken);

        var followersCount = await dbContext.Follows.CountAsync(follow => follow.FolloweeId == user.Id, cancellationToken);
        var followingCount = await dbContext.Follows.CountAsync(follow => follow.FollowerId == user.Id, cancellationToken);

        var viewerId = principal.GetUserIdOrNull();
        bool? isFollowing = viewerId is null
            ? null
            : await dbContext.Follows.AnyAsync(
                follow => follow.FollowerId == viewerId && follow.FolloweeId == user.Id, cancellationToken);

        return TypedResults.Ok(new UserProfileResponse(
            user.UserName!,
            user.DisplayName,
            filmsCount,
            filmsThisYearCount,
            followersCount,
            followingCount,
            isFollowing));
    }

    private static Task<Results<Ok<PagedResponse<UserSummaryResponse>>, NotFound, ValidationProblem>> GetFollowers(
        string username, [AsParameters] PageQuery page, ClaimsPrincipal principal,
        UserManager<User> userManager, UserSummaryReader reader, CancellationToken cancellationToken) =>
        GetUserListAsync(username, page, userManager, (userId, ct) =>
            reader.GetFollowersAsync(userId, page, principal.GetUserIdOrNull(), ct), cancellationToken);

    private static Task<Results<Ok<PagedResponse<UserSummaryResponse>>, NotFound, ValidationProblem>> GetFollowing(
        string username, [AsParameters] PageQuery page, ClaimsPrincipal principal,
        UserManager<User> userManager, UserSummaryReader reader, CancellationToken cancellationToken) =>
        GetUserListAsync(username, page, userManager, (userId, ct) =>
            reader.GetFollowingAsync(userId, page, principal.GetUserIdOrNull(), ct), cancellationToken);

    private static async Task<Results<Ok<PagedResponse<UserSummaryResponse>>, ValidationProblem>> SearchUsers(
        string? query,
        [AsParameters] PageQuery page,
        ClaimsPrincipal principal,
        UserSummaryReader reader,
        CancellationToken cancellationToken)
    {
        // Mesma normalização do value object Username, para "Ana" achar "ana_souza".
        var prefix = query?.Trim().ToLowerInvariant() ?? string.Empty;

        var errors = page.Validate() ?? [];
        if (prefix.Length is 0 or > Username.MaxLength)
        {
            errors["query"] = [$"Informe de 1 a {Username.MaxLength} caracteres do username."];
        }
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return TypedResults.Ok(await reader.SearchAsync(prefix, page, principal.GetUserIdOrNull(), cancellationToken));
    }

    /// <summary>O que seguidores e seguidos têm em comum: validar a página e achar o usuário (ou 404).</summary>
    private static async Task<Results<Ok<PagedResponse<UserSummaryResponse>>, NotFound, ValidationProblem>> GetUserListAsync(
        string username,
        PageQuery page,
        UserManager<User> userManager,
        Func<Guid, CancellationToken, Task<PagedResponse<UserSummaryResponse>>> load,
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

        return TypedResults.Ok(await load(user.Id, cancellationToken));
    }
}
