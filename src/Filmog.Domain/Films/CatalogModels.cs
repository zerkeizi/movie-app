namespace Filmog.Domain.Films;

// Tipos que a porta IFilmCatalog devolve. Nenhum deles sabe de onde os dados vieram.

public sealed record CatalogSearchPage(
    IReadOnlyList<CatalogFilmSummary> Results, int Page, int TotalPages, int TotalResults);

public sealed record CatalogFilmSummary(
    string CatalogId, string Title, string OriginalTitle, int? ReleaseYear, string? PosterUrl);

public sealed record CatalogFilm(
    string CatalogId,
    string? ImdbId,
    string Title,
    string OriginalTitle,
    int? ReleaseYear,
    string? PosterUrl,
    string? Overview,
    int? RuntimeMinutes,
    IReadOnlyList<string> Genres);
