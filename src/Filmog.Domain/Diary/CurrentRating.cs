namespace Filmog.Domain.Diary;

/// <summary>
/// Current Rating (glossário): a nota de um usuário para um filme é a Rating do Diary Entry mais
/// recente, na ordem do Diary, que tenha Rating. Nunca é gravada; é sempre calculada.
/// </summary>
public static class CurrentRating
{
    /// <param name="entries">Os registros de UM usuário para UM filme.</param>
    /// <returns>A nota atual, ou null se nenhum registro tem nota.</returns>
    public static Rating? Of(IEnumerable<(DiaryPosition Position, Rating? Rating)> entries) =>
        entries
            .Where(entry => entry.Rating is not null)
            .OrderByDescending(entry => entry.Position) // usa o IComparable do DiaryPosition
            .Select(entry => entry.Rating)
            .FirstOrDefault();
}
