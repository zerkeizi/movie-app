using Filmog.Domain.Common;

namespace Filmog.Domain.Films;

/// <summary>
/// Cópia local mínima de um filme do Catalog, criada na primeira vez que alguém o registra
/// (ADRs 0002 e 0006).
/// </summary>
public sealed class Film
{
    public const int MinReleaseYear = 1870;
    public const int CatalogIdMaxLength = 50;
    public const int ImdbIdMaxLength = 20;

    public Guid Id { get; private set; }

    /// <summary>Id do filme no Catalog. String porque cada fornecedor tem seu formato ("348", "tt0078748"...).</summary>
    public string CatalogId { get; private set; } = null!;     // preenchidos pelo Create ou pelo EF

    /// <summary>Id no IMDb, quando o Catalog informa. Serve de ponte numa eventual troca de fornecedor.</summary>
    public string? ImdbId { get; private set; }

    public string Title { get; private set; } = null!;
    public string OriginalTitle { get; private set; } = null!;
    public int? ReleaseYear { get; private set; }

    /// <summary>URL completa do pôster, já pronta para o front exibir.</summary>
    public string? PosterUrl { get; private set; }

    // Usado pelo EF Core ao carregar do banco.
    private Film() { }

    public static Film Create(
        string catalogId, string? imdbId, string title, string originalTitle, int? releaseYear, string? posterUrl)
    {
        if (string.IsNullOrWhiteSpace(catalogId) || catalogId.Trim().Length > CatalogIdMaxLength)
        {
            throw new DomainValidationException(
                "catalogId", $"O id do catálogo é obrigatório e tem no máximo {CatalogIdMaxLength} caracteres.");
        }

        if (imdbId?.Trim().Length > ImdbIdMaxLength)
        {
            throw new DomainValidationException("imdbId", $"O id do IMDb tem no máximo {ImdbIdMaxLength} caracteres.");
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
            CatalogId = catalogId.Trim(),
            ImdbId = BlankToNull(imdbId),
            Title = title.Trim(),
            OriginalTitle = originalTitle.Trim(),
            ReleaseYear = releaseYear,
            PosterUrl = BlankToNull(posterUrl),
        };
    }

    /// <summary>Cria o Film a partir do que o Catalog devolveu (o upsert da etapa 7 usa este atalho).</summary>
    public static Film FromCatalog(CatalogFilm film) =>
        Create(film.CatalogId, film.ImdbId, film.Title, film.OriginalTitle, film.ReleaseYear, film.PosterUrl);

    private static string? BlankToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
