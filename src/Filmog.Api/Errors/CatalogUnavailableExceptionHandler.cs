using Filmog.Domain.Films;
using Microsoft.AspNetCore.Diagnostics;

namespace Filmog.Api.Errors;

/// <summary>Catálogo de filmes fora do ar (depois das retentativas) vira 503: o problema é temporário e não é do cliente.</summary>
internal sealed class CatalogUnavailableExceptionHandler(
    IProblemDetailsService problemDetailsService, ILogger<CatalogUnavailableExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not CatalogUnavailableException)
        {
            return false;
        }

        logger.LogWarning(exception, "Catálogo de filmes indisponível.");
        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "O serviço de filmes está indisponível no momento. Tente novamente em instantes.",
            },
        });
    }
}
