using Filmog.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace Filmog.Api.Errors;

/// <summary>
/// Converte <see cref="DomainValidationException"/> em 400 (ProblemDetails) num lugar só,
/// para que os endpoints não precisem de try/catch.
/// </summary>
internal sealed class DomainValidationExceptionHandler(IProblemDetailsService problemDetailsService)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainValidationException validation)
        {
            return false; // não é nossa: deixa o próximo handler (ou o 500 padrão) tratar
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new HttpValidationProblemDetails(
                new Dictionary<string, string[]> { [validation.Field] = [validation.Message] })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Dados inválidos.",
            },
        });
    }
}
