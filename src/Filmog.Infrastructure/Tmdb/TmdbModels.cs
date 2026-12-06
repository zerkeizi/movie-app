namespace Filmog.Infrastructure.Tmdb;

// DTOs internos: espelham o JSON da TMDB (snake_case convertido pela naming policy).
// "internal" = invisíveis fora deste projeto; o resto da aplicação só vê os tipos Catalog* do Domain.

internal sealed record SearchResponseDto(int Page, List<MovieSummaryDto> Results, int TotalPages, int TotalResults);

internal sealed record MovieSummaryDto(
    int Id, string Title, string OriginalTitle, string? ReleaseDate, string? PosterPath);

internal sealed record MovieDetailsDto(
    int Id,
    string? ImdbId,
    string Title,
    string OriginalTitle,
    string? ReleaseDate,
    string? PosterPath,
    string? Overview,
    int? Runtime,
    List<GenreDto>? Genres);

internal sealed record GenreDto(int Id, string Name);
