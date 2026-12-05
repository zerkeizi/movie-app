using Filmog.Domain.Common;

namespace Filmog.Domain.Diary;

/// <summary>
/// Nota de 0,5 a 5 estrelas, em passos de meia estrela.
/// Guardada internamente como meias-estrelas (1 a 10) para evitar qualquer arredondamento.
/// </summary>
public sealed record Rating
{
    public const int MinHalfStars = 1;
    public const int MaxHalfStars = 10;

    public int HalfStars { get; }

    private Rating(int halfStars) => HalfStars = halfStars;

    public decimal Stars => HalfStars / 2m;

    /// <summary>A partir do valor em estrelas (ex.: 3.5m), como chega pela API.</summary>
    public static Rating FromStars(decimal stars)
    {
        // "m" = literal decimal: 0.5m é exatamente 0,5 (um double teria erro de representação).
        if (stars % 0.5m != 0)
        {
            throw Invalid();
        }

        return FromHalfStars((int)(stars * 2));
    }

    /// <summary>A partir das meias-estrelas (1 a 10), como está no banco.</summary>
    public static Rating FromHalfStars(int halfStars)
    {
        if (halfStars is < MinHalfStars or > MaxHalfStars)
        {
            throw Invalid();
        }

        return new Rating(halfStars);
    }

    private static DomainValidationException Invalid() =>
        new("rating", "A nota deve ser de 0,5 a 5 estrelas, em passos de 0,5.");
}
