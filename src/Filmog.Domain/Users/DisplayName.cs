using Filmog.Domain.Common;

namespace Filmog.Domain.Users;

/// <summary>Nome livre exibido no perfil e no feed.</summary>
public sealed record DisplayName
{
    public const int MaxLength = 50;

    public string Value { get; }

    private DisplayName(string value) => Value = value;

    public static DisplayName Create(string value)
    {
        var trimmed = (value ?? string.Empty).Trim();

        if (trimmed.Length is 0 or > MaxLength)
        {
            throw new DomainValidationException(
                "displayName",
                $"O nome de exibição deve ter de 1 a {MaxLength} caracteres.");
        }

        return new DisplayName(trimmed);
    }

    public override string ToString() => Value;
}
