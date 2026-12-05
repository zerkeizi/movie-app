namespace Filmog.Domain.Common;

/// <summary>
/// Lançada quando um valor viola uma regra do domínio (ex.: username com caractere inválido).
/// A API converte esta exceção em uma resposta 400.
/// </summary>
public sealed class DomainValidationException(string field, string message) : Exception(message)
{
    /// <summary>O conceito que falhou na validação (ex.: "username"), usado na resposta de erro.</summary>
    public string Field { get; } = field;
}
