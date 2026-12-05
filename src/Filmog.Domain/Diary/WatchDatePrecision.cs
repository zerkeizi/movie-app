namespace Filmog.Domain.Diary;

/// <summary>
/// Quanto se sabe sobre quando o filme foi assistido.
/// Os valores numéricos importam: do menos para o mais preciso, eles definem a ordem do Diary
/// dentro de um mesmo período (ADR 0003) — não reordene.
/// </summary>
public enum WatchDatePrecision
{
    Unknown = 0,
    Year = 1,
    Month = 2,
    Day = 3,
}
