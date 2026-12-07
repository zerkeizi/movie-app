using Filmog.Api.Common;
using Filmog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Filmog.Api.Users;

/// <summary>
/// Listas paginadas de usuários (seguidores, seguidos, busca), sempre com o "isFollowing" do ponto
/// de vista de quem está vendo. A etapa 7c vai reaproveitar para o "quem eu sigo assistiu".
/// </summary>
public sealed class UserSummaryReader(FilmogDbContext dbContext)
{
    /// <summary>Quem segue o usuário, do follow mais recente ao mais antigo.</summary>
    public Task<PagedResponse<UserSummaryResponse>> GetFollowersAsync(
        Guid userId, PageQuery page, Guid? viewerId, CancellationToken cancellationToken) =>
        ToPageAsync(
            from follow in dbContext.Follows
            where follow.FolloweeId == userId
            join user in dbContext.Users on follow.FollowerId equals user.Id
            orderby follow.CreatedAt descending, user.Id
            select new UserRow(user.Id, user.UserName!, user.DisplayName),
            page, viewerId, cancellationToken);

    /// <summary>Quem o usuário segue, do follow mais recente ao mais antigo.</summary>
    public Task<PagedResponse<UserSummaryResponse>> GetFollowingAsync(
        Guid userId, PageQuery page, Guid? viewerId, CancellationToken cancellationToken) =>
        ToPageAsync(
            from follow in dbContext.Follows
            where follow.FollowerId == userId
            join user in dbContext.Users on follow.FolloweeId equals user.Id
            orderby follow.CreatedAt descending, user.Id
            select new UserRow(user.Id, user.UserName!, user.DisplayName),
            page, viewerId, cancellationToken);

    /// <summary>
    /// Quem o visitante segue e já registrou o filme, cada pessoa uma vez só (mesmo com Rewatch),
    /// de quem registrou mais recentemente para quem registrou há mais tempo.
    /// </summary>
    public Task<PagedResponse<UserSummaryResponse>> GetFollowingWhoWatchedAsync(
        Guid viewerId, string catalogId, PageQuery page, CancellationToken cancellationToken) =>
        ToPageAsync(
            from entry in dbContext.DiaryEntries
            join film in dbContext.Films on entry.FilmId equals film.Id
            join user in dbContext.Users on entry.UserId equals user.Id
            where film.CatalogId == catalogId
                && dbContext.Follows.Any(follow => follow.FollowerId == viewerId && follow.FolloweeId == entry.UserId)
            // GROUP BY usuário: várias linhas (um registro por vez assistida) viram uma por pessoa.
            group entry by new { user.Id, user.UserName, user.DisplayName } into byUser
            orderby byUser.Max(entry => entry.CreatedAt) descending, byUser.Key.Id
            select new UserRow(byUser.Key.Id, byUser.Key.UserName!, byUser.Key.DisplayName),
            page, viewerId, cancellationToken);

    /// <param name="usernamePrefix">Já normalizado (minúsculas, sem espaços).</param>
    public Task<PagedResponse<UserSummaryResponse>> SearchAsync(
        string usernamePrefix, PageQuery page, Guid? viewerId, CancellationToken cancellationToken) =>
        ToPageAsync(
            dbContext.Users
                // O Npgsql traduz para LIKE @prefix || '%' e escapa o "_" (curinga no LIKE) do termo.
                .Where(user => user.UserName!.StartsWith(usernamePrefix))
                .OrderBy(user => user.UserName)
                .Select(user => new UserRow(user.Id, user.UserName!, user.DisplayName)),
            page, viewerId, cancellationToken);

    private async Task<PagedResponse<UserSummaryResponse>> ToPageAsync(
        IQueryable<UserRow> users, PageQuery page, Guid? viewerId, CancellationToken cancellationToken)
    {
        var (rows, totalItems) = await users.ToPageAsync(page, cancellationToken);

        // Evita o "N+1": em vez de uma consulta "eu sigo X?" para cada item da página (N consultas),
        // uma só pergunta "quais destes ids eu sigo?".
        HashSet<Guid>? followedByViewer = null;
        if (viewerId is not null)
        {
            var ids = rows.Select(row => row.Id).ToList();
            followedByViewer = (await dbContext.Follows
                .Where(follow => follow.FollowerId == viewerId && ids.Contains(follow.FolloweeId))
                .Select(follow => follow.FolloweeId)
                .ToListAsync(cancellationToken))
                .ToHashSet();
        }

        var items = rows
            .Select(row => new UserSummaryResponse(row.Username, row.DisplayName, followedByViewer?.Contains(row.Id)))
            .ToList();

        return new PagedResponse<UserSummaryResponse>(items, page.PageNumber, page.Size, totalItems);
    }

    private sealed record UserRow(Guid Id, string Username, string DisplayName);
}
