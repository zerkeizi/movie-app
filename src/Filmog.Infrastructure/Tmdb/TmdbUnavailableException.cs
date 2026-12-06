namespace Filmog.Infrastructure.Tmdb;

/// <summary>A TMDB não respondeu com sucesso, mesmo depois das retentativas. A API converte em 503.</summary>
public sealed class TmdbUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
