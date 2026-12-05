using System.Text.RegularExpressions;
using Filmog.Domain.Common;

namespace Filmog.Domain.Users;

/// <summary>
/// Identidade pública de um usuário (aparece na URL do perfil). Sempre válida:
/// só pode ser obtida via <see cref="Create"/>.
/// </summary>
public sealed partial record Username
{
    public const int MinLength = 3;
    public const int MaxLength = 20;

    private static readonly HashSet<string> Reserved =
    [
        "about", "admin", "api", "auth", "filmog", "health", "help", "login", "logout",
        "openapi", "register", "root", "settings", "support", "system",
    ];

    public string Value { get; }

    private Username(string value) => Value = value;

    public static Username Create(string value)
    {
        var normalized = (value ?? string.Empty).Trim().ToLowerInvariant();

        if (!AllowedPattern().IsMatch(normalized))
        {
            throw new DomainValidationException(
                "username",
                $"O username deve ter de {MinLength} a {MaxLength} caracteres, usando apenas letras minúsculas sem acento, dígitos e _.");
        }

        if (Reserved.Contains(normalized))
        {
            throw new DomainValidationException("username", $"O username '{normalized}' é reservado.");
        }

        return new Username(normalized);
    }

    public override string ToString() => Value;

    // Source generator: o regex é compilado em tempo de build, não em runtime.
    [GeneratedRegex("^[a-z0-9_]{3,20}$")]
    private static partial Regex AllowedPattern();
}
