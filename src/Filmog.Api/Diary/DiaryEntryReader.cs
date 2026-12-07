using Filmog.Api.Common;
using Filmog.Domain.Diary;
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
        var rows = await Rows(dbContext.DiaryEntries.Where(entry => entry.Id == id)).ToListAsync(cancellationToken);
        return (await ToResponsesAsync(rows, cancellationToken)).SingleOrDefault();
    }

    /// <summary>O Diary de um usuário, do mais recente para o mais antigo (o inverso da ordem do Diary).</summary>
    public async Task<PagedResponse<DiaryEntryResponse>> GetDiaryAsync(
        Guid userId, PageQuery page, CancellationToken cancellationToken)
    {
        var (rows, totalItems) = await Rows(dbContext.DiaryEntries.Where(entry => entry.UserId == userId))
            .ToPageAsync(page, cancellationToken);

        return new PagedResponse<DiaryEntryResponse>(
            await ToResponsesAsync(rows, cancellationToken), page.PageNumber, page.Size, totalItems);
    }

    /// <summary>
    /// Junta registro, filme e usuário numa linha só, já na ordem de exibição. "from ... join ... select"
    /// é a query syntax do LINQ: o EF traduz para um SELECT com INNER JOINs, e o Select final traz só
    /// as colunas usadas (e sem change tracking, já que o resultado não é uma entidade).
    /// </summary>
    private IQueryable<DiaryEntryRow> Rows(IQueryable<DiaryEntry> entries) =>
        from entry in entries
        join film in dbContext.Films on entry.FilmId equals film.Id
        join user in dbContext.Users on entry.UserId equals user.Id
        // Inverso exato de DiaryPosition. "Date == null" primeiro (false < true) põe os sem data no
        // fim: o DESC do Postgres colocaria os NULLs no começo, e o LINQ não tem "NULLS LAST".
        orderby entry.WatchDate.Date == null,
            entry.WatchDate.Date descending,
            entry.WatchDate.Precision descending,
            entry.CreatedAt descending,
            entry.Id descending
        select new DiaryEntryRow(
            entry.Id,
            entry.UserId,
            user.UserName!,
            entry.FilmId,
            film.CatalogId,
            film.Title,
            film.ReleaseYear,
            film.PosterUrl,
            entry.WatchDate,
            entry.Rating,
            entry.Review,
            entry.CreatedAt);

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
        Guid FilmId,
        string CatalogId,
        string Title,
        int? ReleaseYear,
        string? PosterUrl,
        WatchDate WatchDate,
        Rating? Rating,
        Review? Review,
        DateTimeOffset CreatedAt);
}
