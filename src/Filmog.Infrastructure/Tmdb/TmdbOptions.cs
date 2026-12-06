using System.ComponentModel.DataAnnotations;

namespace Filmog.Infrastructure.Tmdb;

/// <summary>
/// Configuração da TMDB, lida da seção "Tmdb" (appsettings + user-secrets + variáveis de ambiente).
/// Validada no startup: sem ela a API não sobe.
/// </summary>
public sealed class TmdbOptions
{
    public const string SectionName = "Tmdb";

    [Required]
    public Uri BaseUrl { get; set; } = null!;

    /// <summary>Token v4 ("API Read Access Token"). Nunca no appsettings: fica em user-secrets.</summary>
    [Required]
    public string AccessToken { get; set; } = null!;

    [Required]
    public Uri ImageBaseUrl { get; set; } = null!;

    /// <summary>URL completa do pôster no CDN da TMDB (ex.: .../t/p/w342/abc.jpg), ou null se não houver.</summary>
    public string? PosterUrl(string? posterPath, string size = "w342") =>
        string.IsNullOrWhiteSpace(posterPath)
            ? null
            : new Uri(ImageBaseUrl, $"{size}{posterPath}").ToString();
}
