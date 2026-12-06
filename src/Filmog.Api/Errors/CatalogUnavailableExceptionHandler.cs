using Filmog.Infrastructure.Tmdb;
using Microsoft.AspNetCore.Diagnostics;

namespace Filmog.Api.Errors;

/// <summary>TMDB fora do ar (depois das retentativas) vira 503: o problema é temporário e não é do cliente.</summary>
internal sealed class TmdbUnavailableExceptionHandler(
    IProblemDetailsService problemDetailsService, ILogger<TmdbUnavailableExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not TmdbUnavailableException)
        {
            return false;
        }

        logger.LogWarning(exception, "TMDB indisponível.");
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
