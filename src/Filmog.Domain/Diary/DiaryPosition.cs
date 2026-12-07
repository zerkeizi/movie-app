namespace Filmog.Domain.Diary;

/// <summary>
/// Onde um Diary Entry fica na ordem do Diary (glossário): sem data primeiro, depois cronológico,
/// e dentro do mesmo período o menos preciso antes (2015 → 2015-03 → 2015-03-10). Empates são
/// desfeitos por quando o registro foi criado e, por fim, pelo id (só para a ordem ser sempre a mesma).
/// </summary>
/// <remarks>
/// "record struct": um valor pequeno, sem identidade, comparável. IComparable faz com que
/// OrderBy, Min, Max e Sort saibam ordenar posições sem precisar de um comparador à parte.
/// </remarks>
public readonly record struct DiaryPosition(WatchDate WatchDate, DateTimeOffset CreatedAt, Guid Id)
    : IComparable<DiaryPosition>
{
    public int CompareTo(DiaryPosition other)
    {
        // Sem data (Date == null) vem antes de qualquer data.
        var byDate = (WatchDate.Date, other.WatchDate.Date) switch
        {
            (null, null) => 0,
            (null, _) => -1,
            (_, null) => 1,
            var (mine, theirs) => mine.Value.CompareTo(theirs.Value),
        };
        if (byDate != 0)
        {
            return byDate;
        }

        // Mesma data de início: Year (1) < Month (2) < Day (3), o menos preciso primeiro.
        var byPrecision = WatchDate.Precision.CompareTo(other.WatchDate.Precision);
        if (byPrecision != 0)
        {
            return byPrecision;
        }

        var byCreation = CreatedAt.CompareTo(other.CreatedAt);
        return byCreation != 0 ? byCreation : Id.CompareTo(other.Id);
    }
}
