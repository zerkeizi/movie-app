namespace Filmog.Domain.Diary;

/// <summary>
/// Rewatch (glossário): um Diary Entry que não é o primeiro, na ordem do Diary, de um usuário
/// para aquele filme. Nunca é gravado; é sempre calculado a partir dos registros.
/// </summary>
public static class Rewatch
{
    /// <summary>
    /// Recebe registros de UM usuário e devolve os ids dos que são a primeira vez assistida de cada filme.
    /// Para estar certo, precisa receber TODOS os registros do usuário para os filmes em questão.
    /// </summary>
    public static IReadOnlySet<Guid> FirstWatchIds(IEnumerable<(Guid FilmId, DiaryPosition Position)> entries) =>
        entries
            .GroupBy(entry => entry.FilmId)
            .Select(film => film.Min(entry => entry.Position).Id) // Min usa o IComparable da posição
            .ToHashSet();
}
