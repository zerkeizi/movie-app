namespace Filmog.Infrastructure.Tmdb;

// ---------- Tipos públicos: o que o resto da aplicação enxerga da TMDB ----------

public sealed record TmdbSearchPage(
    IReadOnlyList<TmdbMovieSummary> Results, int Page, int TotalPages, int TotalResults);

public sealed record TmdbMovieSummary(
    int TmdbId, string Title, string OriginalTitle, int? ReleaseYear, string? PosterPath);

public sealed record TmdbMovieDetails(
    int TmdbId,
    string Title,
    string OriginalTitle,
    int? ReleaseYear,
    string? PosterPath,
    string? Overview,
    int? RuntimeMinutes,
    IReadOnlyList<string> Genres);

// ---------- DTOs internos: espelham o JSON da TMDB (snake_case convertido pela naming policy) ----------

internal sealed record SearchResponseDto(int Page, List<MovieSummaryDto> Results, int TotalPages, int TotalResults);

internal sealed record MovieSummaryDto(
    int Id, string Title, string OriginalTitle, string? ReleaseDate, string? PosterPath);

internal sealed record MovieDetailsDto(
    int Id,
    string Title,
    string OriginalTitle,
    string? ReleaseDate,
    string? PosterPath,
    string? Overview,
    int? Runtime,
    List<GenreDto>? Genres);

internal sealed record GenreDto(int Id, string Name);
