using Filmog.Domain.Common;

namespace Filmog.Domain.Diary;

/// <summary>Texto escrito pelo usuário em um Diary Entry. Só existe dentro de um registro.</summary>
public sealed record Review
{
    public const int MaxLength = 2000;

    public string Text { get; }

    private Review(string text) => Text = text;

    public static Review Create(string text)
    {
        var trimmed = (text ?? string.Empty).Trim();

        if (trimmed.Length is 0 or > MaxLength)
        {
            throw new DomainValidationException("review", $"A review deve ter de 1 a {MaxLength} caracteres.");
        }

        return new Review(trimmed);
    }

    public override string ToString() => Text;
}
