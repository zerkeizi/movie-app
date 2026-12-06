namespace Filmog.Domain.Films;

/// <summary>
/// Porta para o Catalog: a fonte externa de filmes (glossário). O Domain declara o que precisa,
/// na língua do Filmog; quem fala com o fornecedor de verdade (hoje, a TMDB) é um adaptador na
/// Infrastructure, ligado a esta interface na DI (ADR 0006).
/// </summary>
/// <remarks>
/// Quando o catálogo não pode ser consultado (fora do ar, lento, mal configurado), os métodos
/// lançam <see cref="CatalogUnavailableException"/>.
/// </remarks>
public interface IFilmCatalog
{
    Task<CatalogSearchPage> SearchAsync(string query, int page, CancellationToken cancellationToken);

    /// <returns>O filme, ou <c>null</c> se o catálogo não o conhece.</returns>
    Task<CatalogFilm?> GetAsync(string catalogId, CancellationToken cancellationToken);
}
