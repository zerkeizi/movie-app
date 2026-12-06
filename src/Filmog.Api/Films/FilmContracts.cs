namespace Filmog.Api.Films;

public sealed record FilmSummaryResponse(
    string CatalogId, string Title, string OriginalTitle, int? ReleaseYear, string? PosterUrl);

public sealed record FilmSearchResponse(
    IReadOnlyList<FilmSummaryResponse> Results, int Page, int TotalPages, int TotalResults);

public sealed record FilmDetailsResponse(
    string CatalogId,
    string Title,
    string OriginalTitle,
    int? ReleaseYear,
    string? PosterUrl,
    string? Overview,
    int? RuntimeMinutes,
    IReadOnlyList<string> Genres);
