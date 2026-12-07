using Microsoft.EntityFrameworkCore;

namespace Filmog.Api.Common;

/// <summary>
/// ?page=&amp;pageSize= da query string. Usado com [AsParameters]: o Minimal API preenche cada
/// propriedade a partir da query, como se fossem parâmetros soltos do endpoint.
/// </summary>
public sealed record PageQuery(int? Page, int? PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int PageNumber => Page ?? 1;
    public int Size => PageSize ?? DefaultPageSize;

    /// <returns>Os erros no formato do ValidationProblem, ou null se estiver tudo certo.</returns>
    public Dictionary<string, string[]>? Validate()
    {
        var errors = new Dictionary<string, string[]>();
        if (PageNumber < 1)
        {
            errors["page"] = ["A página deve ser 1 ou maior."];
        }
        if (Size is < 1 or > MaxPageSize)
        {
            errors["pageSize"] = [$"O tamanho da página deve estar entre 1 e {MaxPageSize}."];
        }
        return errors.Count > 0 ? errors : null;
    }
}

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems);

public static class PagingExtensions
{
    /// <summary>
    /// Executa duas queries: COUNT(*) do filtro inteiro e a página (LIMIT/OFFSET).
    /// A query precisa já estar ordenada: sem ORDER BY, "página 2" não tem significado.
    /// </summary>
    public static async Task<(List<T> Items, int TotalItems)> ToPageAsync<T>(
        this IQueryable<T> query, PageQuery page, CancellationToken cancellationToken)
    {
        var totalItems = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page.PageNumber - 1) * page.Size)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }
}
