namespace Filmog.Domain.Films;

/// <summary>
/// O Catalog não pôde ser consultado (mesmo depois das retentativas). Faz parte do contrato de
/// <see cref="IFilmCatalog"/>: qualquer adaptador lança esta exceção, e a API a converte em 503.
/// </summary>
public sealed class CatalogUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
