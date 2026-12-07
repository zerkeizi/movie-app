namespace Filmog.Infrastructure.Persistence;

/// <summary>
/// Nomes de constraints e índices que a Api precisa reconhecer quando o banco recusa um SaveChanges
/// (ver <see cref="DbUpdateExceptionExtensions.IsUniqueViolation"/>). As configurações são internal;
/// estes nomes são o pedaço delas que faz parte do "contrato" da Infrastructure.
/// </summary>
public static class DatabaseConstraints
{
    /// <summary>No máximo um Diary Entry sem Watch Date por usuário e filme.</summary>
    public const string UndatedDiaryEntryUnique = "ix_diary_entries_user_id_film_id_undated";

    /// <summary>Um Film por Catalog Id.</summary>
    public const string FilmCatalogIdUnique = "ix_films_catalog_id";
}
