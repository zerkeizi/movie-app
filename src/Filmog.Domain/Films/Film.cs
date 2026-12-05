using Filmog.Domain.Common;

namespace Filmog.Domain.Films;

/// <summary>
/// Cópia local mínima de um filme da TMDB, criada na primeira vez que alguém o registra (ADR 0002).
/// </summary>
public sealed class Film
{
    public const int MinReleaseYear = 1870;

    public Guid Id { get; private set; }
    public int TmdbId { get; private set; }
    public string Title { get; private set; } = null!;          // preenchidos pelo Create ou pelo EF
    public string OriginalTitle { get; private set; } = null!;
    public int? ReleaseYear { get; private set; }
    public string? PosterPath { get; private set; }

    // Usado pelo EF Core ao carregar do banco.
    private Film() { }

    public static Film Create(int tmdbId, string title, string originalTitle, int? releaseYear, string? posterPath)
    {
        if (tmdbId <= 0)
        {
            throw new DomainValidationException("tmdbId", "O id da TMDB deve ser positivo.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainValidationException("title", "O título é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(originalTitle))
        {
            throw new DomainValidationException("originalTitle", "O título original é obrigatório.");
        }

        if (releaseYear < MinReleaseYear)
        {
            throw new DomainValidationException("releaseYear", $"O ano de lançamento deve ser {MinReleaseYear} ou posterior.");
        }

        return new Film
        {
            Id = Guid.CreateVersion7(),
            TmdbId = tmdbId,
            Title = title.Trim(),
            OriginalTitle = originalTitle.Trim(),
            ReleaseYear = releaseYear,
            PosterPath = string.IsNullOrWhiteSpace(posterPath) ? null : posterPath,
        };
    }
}
