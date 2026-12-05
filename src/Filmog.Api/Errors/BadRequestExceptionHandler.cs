using Microsoft.AspNetCore.Diagnostics;

namespace Filmog.Api.Errors;

/// <summary>
/// Converte <see cref="BadHttpRequestException"/> (ex.: JSON com campo obrigatório ausente)
/// em 400 (ProblemDetails). Sem isso, a exceção chegaria ao handler padrão e viraria 500.
/// </summary>
internal sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetailsService, IHostEnvironment environment)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = badRequest.StatusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = badRequest.StatusCode,
                Title = "Requisição inválida.",
                // Em dev, a mensagem interna diz qual campo falhou; fora de dev ela expõe nomes de tipos internos.
                Detail = environment.IsDevelopment()
                    ? badRequest.InnerException?.Message ?? badRequest.Message
                    : "Corpo da requisição inválido ou com campos obrigatórios ausentes.",
            },
        });
    }
}
