using Filmog.Api.Common;
using Filmog.Domain.Diary;
using Filmog.Domain.Films;
using Filmog.Infrastructure.Identity;
using Filmog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Filmog.Api.Diary;

/// <summary>
/// Lado de leitura dos Diary Entries: monta as respostas (registro + filme + username) e calcula o
/// Rewatch. Fica separado dos endpoints porque o Feed (etapa 7c) vai reaproveitar o mesmo formato.
/// </summary>
public sealed class DiaryEntryReader(FilmogDbContext dbContext)
{
    public async Task<DiaryEntryResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await ToRows(Join(dbContext.DiaryEntries.Where(entry => entry.Id == id))).ToListAsync(cancellationToken);
        return (await ToResponsesAsync(rows, cancellationToken)).SingleOrDefault();
    }

    /// <summary>O Diary de um usuário, do mais recente para o mais antigo (o inverso da ordem do Diary).</summary>
    public async Task<PagedResponse<DiaryEntryResponse>> GetDiaryAsync(
        Guid userId, PageQuery page, CancellationToken cancellationToken)
    {
        var entries = Join(dbContext.DiaryEntries.Where(entry => entry.UserId == userId));
        var (rows, totalItems) = await ToRows(InDiaryDisplayOrder(entries)).ToPageAsync(page, cancellationToken);

        return new PagedResponse<DiaryEntryResponse>(
            await ToResponsesAsync(rows, cancellationToken), page.PageNumber, page.Size, totalItems);
    }

    /// <summary>
    /// Feed (glossário): os registros de quem o visitante segue, do mais recentemente criado ao mais
    /// antigo, sem levar em conta o Watch Date. Os registros do próprio visitante não entram.
    /// </summary>
    public async Task<PagedResponse<DiaryEntryResponse>> GetFeedAsync(
        Guid viewerId, PageQuery page, CancellationToken cancellationToken)
    {
        // "Any" dentro do Where vira um EXISTS (SELECT 1 FROM follows WHERE ...) no SQL.
        var entries = Join(dbContext.DiaryEntries.Where(entry =>
            dbContext.Follows.Any(follow => follow.FollowerId == viewerId && follow.FolloweeId == entry.UserId)));

        var (rows, totalItems) = await ToRows(InFeedOrder(entries)).ToPageAsync(page, cancellationToken);

        return new PagedResponse<DiaryEntryResponse>(
            await ToResponsesAsync(rows, cancellationToken), page.PageNumber, page.Size, totalItems);
    }

    /// <summary>
    /// Todos os registros de um usuário para um filme (na página do filme, os "meus registros"),
    /// na ordem de exibição do Diary, mais a Current Rating. Sem paginação: são poucos por filme.
    /// </summary>
    public async Task<MyFilmEntriesResponse> GetForUserAndFilmAsync(
        Guid userId, string catalogId, CancellationToken cancellationToken)
    {
        var entries = Join(dbContext.DiaryEntries.Where(entry => entry.UserId == userId))
            .Where(joined => joined.Film.CatalogId == catalogId);

        var rows = await ToRows(InDiaryDisplayOrder(entries)).ToListAsync(cancellationToken);

        // As linhas já são TODOS os registros do usuário para o filme: o Domain decide a nota atual.
        var currentRating = CurrentRating.Of(
            rows.Select(row => (new DiaryPosition(row.WatchDate, row.CreatedAt, row.Id), row.Rating)));

        return new MyFilmEntriesResponse(currentRating?.Stars, await ToResponsesAsync(rows, cancellationToken));
    }

    // A query é montada em peças que se encaixam: Join (de onde vêm os dados) → ordem → ToRows
    // (o formato final). Cada peça recebe e devolve um IQueryable, então nada vai ao banco até o
    // ToListAsync/ToPageAsync: o EF junta tudo e gera um SELECT só. É o mesmo princípio de um query
    // builder (Knex, o Eloquent do Laravel): encadear não executa; só o "get" final executa.

    /// <summary>
    /// Registro + filme + usuário. "from ... join ... select" é a query syntax do LINQ: o EF traduz
    /// para INNER JOINs. A classe intermediária deixa a ordenação acessar as três entidades.
    /// </summary>
    private IQueryable<JoinedEntry> Join(IQueryable<DiaryEntry> entries) =>
        from entry in entries
        join film in dbContext.Films on entry.FilmId equals film.Id
        join user in dbContext.Users on entry.UserId equals user.Id
        select new JoinedEntry { Entry = entry, Film = film, User = user };

    /// <summary>
    /// Do mais recente ao mais antigo: o inverso exato de DiaryPosition. "Date == null" primeiro
    /// (false &lt; true) põe os sem data no fim: o DESC do Postgres colocaria os NULLs no começo, e o
    /// LINQ não tem "NULLS LAST".
    /// </summary>
    private static IQueryable<JoinedEntry> InDiaryDisplayOrder(IQueryable<JoinedEntry> entries) =>
        entries
            .OrderBy(joined => joined.Entry.WatchDate.Date == null)
            .ThenByDescending(joined => joined.Entry.WatchDate.Date)
            .ThenByDescending(joined => joined.Entry.WatchDate.Precision)
            .ThenByDescending(joined => joined.Entry.CreatedAt)
            .ThenByDescending(joined => joined.Entry.Id);

    /// <summary>Do mais recentemente criado ao mais antigo (o id desempata registros do mesmo instante).</summary>
    private static IQueryable<JoinedEntry> InFeedOrder(IQueryable<JoinedEntry> entries) =>
        entries
            .OrderByDescending(joined => joined.Entry.CreatedAt)
            .ThenByDescending(joined => joined.Entry.Id);

    /// <summary>O Select final traz só as colunas usadas, sem change tracking (não é uma entidade).</summary>
    private static IQueryable<DiaryEntryRow> ToRows(IQueryable<JoinedEntry> entries) =>
        entries.Select(joined => new DiaryEntryRow(
            joined.Entry.Id,
            joined.Entry.UserId,
            joined.User.UserName!,
            joined.User.DisplayName,
            joined.Entry.FilmId,
            joined.Film.CatalogId,
            joined.Film.Title,
            joined.Film.ReleaseYear,
            joined.Film.PosterUrl,
            joined.Entry.WatchDate,
            joined.Entry.Rating,
            joined.Entry.Review,
            joined.Entry.CreatedAt));

    private async Task<List<DiaryEntryResponse>> ToResponsesAsync(
        List<DiaryEntryRow> rows, CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        // Rewatch depende dos OUTROS registros: buscamos todos os registros desses usuários para
        // esses filmes (só as colunas da posição) e deixamos o Domain decidir qual é o primeiro.
        var userIds = rows.Select(row => row.UserId).Distinct().ToList();
        var filmIds = rows.Select(row => row.FilmId).Distinct().ToList();

        var related = await dbContext.DiaryEntries
            .Where(entry => userIds.Contains(entry.UserId) && filmIds.Contains(entry.FilmId)) // vira "= ANY(@ids)"
            .Select(entry => new { entry.UserId, entry.FilmId, entry.WatchDate, entry.CreatedAt, entry.Id })
            .ToListAsync(cancellationToken);

        var firstWatchIds = related
            .GroupBy(entry => entry.UserId)
            .SelectMany(byUser => Rewatch.FirstWatchIds(
                byUser.Select(entry => (entry.FilmId, new DiaryPosition(entry.WatchDate, entry.CreatedAt, entry.Id)))))
            .ToHashSet();

        return rows.Select(row => new DiaryEntryResponse(
                row.Id,
                row.Username,
                row.DisplayName,
                new DiaryFilmResponse(row.CatalogId, row.Title, row.ReleaseYear, row.PosterUrl),
                new WatchDateDto(row.WatchDate.Year, row.WatchDate.Month, row.WatchDate.Day),
                row.Rating?.Stars,
                row.Review?.Text,
                IsRewatch: !firstWatchIds.Contains(row.Id),
                row.CreatedAt))
            .ToList();
    }

    private sealed record DiaryEntryRow(
        Guid Id,
        Guid UserId,
        string Username,
        string DisplayName,
        Guid FilmId,
        string CatalogId,
        string Title,
        int? ReleaseYear,
        string? PosterUrl,
        WatchDate WatchDate,
        Rating? Rating,
        Review? Review,
        DateTimeOffset CreatedAt);

    private sealed class JoinedEntry
    {
        public required DiaryEntry Entry { get; init; }
        public required Film Film { get; init; }
        public required User User { get; init; }
    }
}
