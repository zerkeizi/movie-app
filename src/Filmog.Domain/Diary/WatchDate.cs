using Filmog.Domain.Common;

namespace Filmog.Domain.Diary;

/// <summary>
/// Quando o filme de um Diary Entry foi assistido: data completa, só ano e mês, só ano, ou desconhecida.
/// <see cref="Date"/> guarda o início do período (2015 → 2015-01-01; 2015-03 → 2015-03-01).
/// </summary>
public sealed record WatchDate
{
    public const int MinYear = 1870;

    /// <summary>"Assisti, mas não sei quando." Um valor válido, não a ausência de valor.</summary>
    public static readonly WatchDate Unknown = new(null, WatchDatePrecision.Unknown);

    public DateOnly? Date { get; }
    public WatchDatePrecision Precision { get; }

    private WatchDate(DateOnly? date, WatchDatePrecision precision)
    {
        Date = date;
        Precision = precision;
    }

    public int? Year => Date?.Year;
    public int? Month => Precision >= WatchDatePrecision.Month ? Date?.Month : null;
    public int? Day => Precision == WatchDatePrecision.Day ? Date?.Day : null;

    /// <param name="todayUtc">
    /// A data de hoje em UTC. Recebida como parâmetro para que o Domain não dependa do relógio.
    /// </param>
    public static WatchDate Create(int? year, int? month, int? day, DateOnly todayUtc)
    {
        if (year is null && month is null && day is null)
        {
            return Unknown;
        }

        if (year is null)
        {
            throw Invalid("Informe o ano para usar mês ou dia.");
        }

        if (day is not null && month is null)
        {
            throw Invalid("Informe o mês para usar o dia.");
        }

        // Tolerância de um dia: o "hoje" de quem está no fuso mais adiantado (UTC+14)
        // pode ser o "amanhã" em UTC. Assim não precisamos saber o fuso de cada usuário.
        var latestAllowed = todayUtc.AddDays(1);

        if (year < MinYear || year > latestAllowed.Year)
        {
            throw Invalid($"O ano deve estar entre {MinYear} e {latestAllowed.Year}.");
        }

        if (month is < 1 or > 12)
        {
            throw Invalid("O mês deve estar entre 1 e 12.");
        }

        if (day is not null && (day < 1 || day > DateTime.DaysInMonth(year.Value, month!.Value)))
        {
            throw Invalid("Essa data não existe.");
        }

        var (start, precision) = (month, day) switch
        {
            (null, _) => (new DateOnly(year.Value, 1, 1), WatchDatePrecision.Year),
            (_, null) => (new DateOnly(year.Value, month.Value, 1), WatchDatePrecision.Month),
            _ => (new DateOnly(year.Value, month.Value, day.Value), WatchDatePrecision.Day),
        };

        if (start > latestAllowed)
        {
            throw Invalid("A data em que assistiu não pode estar no futuro.");
        }

        return new WatchDate(start, precision);
    }

    private static DomainValidationException Invalid(string message) => new("watchDate", message);
}
