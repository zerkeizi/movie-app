using System.Security.Claims;
using Filmog.Api.Auth;
using Filmog.Domain.Social;
using Filmog.Infrastructure.Identity;
using Filmog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Filmog.Api.Social;

public static class FollowEndpoints
{
    public static IEndpointRouteBuilder MapFollowEndpoints(this IEndpointRouteBuilder app)
    {
        // "{username}" vira um parâmetro de rota disponível para todos os endpoints do grupo.
        var group = app.MapGroup("/users/{username}/follow")
            .WithTags("Social")
            .RequireAuthorization();

        group.MapPut("/", FollowUser);
        group.MapDelete("/", UnfollowUser);

        return app;
    }

    /// <summary>Garante que o usuário logado segue {username}. Idempotente: 204 mesmo se já seguia.</summary>
    private static async Task<Results<NoContent, NotFound>> FollowUser(
        string username,
        ClaimsPrincipal principal,
        UserManager<User> userManager,
        FilmogDbContext dbContext,
        TimeProvider timeProvider)
    {
        var followee = await userManager.FindByNameAsync(username);
        if (followee is null)
        {
            return TypedResults.NotFound();
        }

        var followerId = principal.GetUserId();

        // Valida antes de consultar: seguir a si mesmo lança DomainValidationException (400).
        var follow = Follow.Create(followerId, followee.Id, timeProvider.GetUtcNow());

        var alreadyFollowing = await dbContext.Follows
            .AnyAsync(f => f.FollowerId == followerId && f.FolloweeId == followee.Id);

        if (!alreadyFollowing)
        {
            dbContext.Follows.Add(follow);

            try
            {
                await dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                // Outra requisição criou a mesma relação entre o AnyAsync e o SaveChanges.
                // O resultado desejado ("estou seguindo") foi alcançado: não é erro.
            }
        }

        return TypedResults.NoContent();
    }

    /// <summary>Garante que o usuário logado NÃO segue {username}. Idempotente: 204 mesmo se não seguia.</summary>
    private static async Task<Results<NoContent, NotFound>> UnfollowUser(
        string username,
        ClaimsPrincipal principal,
        UserManager<User> userManager,
        FilmogDbContext dbContext)
    {
        var followee = await userManager.FindByNameAsync(username);
        if (followee is null)
        {
            return TypedResults.NotFound();
        }

        var followerId = principal.GetUserId();

        // DELETE ... WHERE direto no banco, sem carregar a entidade antes.
        await dbContext.Follows
            .Where(f => f.FollowerId == followerId && f.FolloweeId == followee.Id)
            .ExecuteDeleteAsync();

        return TypedResults.NoContent();
    }
}
