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
}
