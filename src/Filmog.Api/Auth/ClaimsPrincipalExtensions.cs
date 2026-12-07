using System.Security.Claims;

namespace Filmog.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Id do usuário autenticado, lido do cookie (claim NameIdentifier) — sem ir ao banco.
    /// Só use em endpoints com RequireAuthorization(); fora deles o claim pode não existir.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Usuário não autenticado."));

    /// <summary>
    /// Id do usuário, ou null para visitante anônimo. Para endpoints públicos que mudam um pouco
    /// quando há login (ex.: "isFollowing" no perfil). O middleware de autenticação lê o cookie em
    /// TODA requisição, mesmo sem RequireAuthorization(); só não barra quem não tem.
    /// </summary>
    public static Guid? GetUserIdOrNull(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.NameIdentifier) is { } id ? Guid.Parse(id) : null;
}
