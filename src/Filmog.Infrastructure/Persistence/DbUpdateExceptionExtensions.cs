using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Filmog.Infrastructure.Persistence;

public static class DbUpdateExceptionExtensions
{
    /// <summary>
    /// Indica se a falha ao salvar foi uma violação de unicidade (código 23505 do Postgres).
    /// Mantém o conhecimento do Npgsql dentro da Infrastructure.
    /// </summary>
    /// <param name="constraintName">Se informado, só retorna true para essa constraint/índice.</param>
    public static bool IsUniqueViolation(this DbUpdateException exception, string? constraintName = null) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
        && (constraintName is null || postgres.ConstraintName == constraintName);
}
