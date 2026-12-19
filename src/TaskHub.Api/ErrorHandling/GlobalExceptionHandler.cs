using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskHub.Application.Abstractions.Persistence;

namespace TaskHub.Api.ErrorHandling;

/// <summary>
/// Tratamento global das exceções que escapam dos casos de uso.
/// </summary>
/// <remarks>
/// É plugado no middleware <c>UseExceptionHandler</c> pela interface <see cref="IExceptionHandler"/>,
/// o mecanismo atual do ASP.NET Core, em vez de um middleware escrito do zero com try/catch.
/// <para>
/// Falhas esperadas nunca chegam aqui: elas voltam como <c>Result</c>. Aqui só chega o que o caso
/// de uso não consegue prever: corrida entre requisições (409) e erros de fato inesperados (500).
/// Para o 500, o cliente recebe só uma mensagem genérica e o traceId; a exceção completa vai para o
/// log. O detalhe da exceção só é anexado à resposta em ambiente de desenvolvimento.
/// </para>
/// </remarks>
internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // O cliente desistiu da requisição: não há para quem responder nem erro a registrar.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return true;
        }

        var (status, detail) = exception switch
        {
            PersistenceConflictException conflict => (StatusCodes.Status409Conflict, conflict.Message),
            BadHttpRequestException badRequest => (badRequest.StatusCode, "Requisição malformada."),
            _ => (StatusCodes.Status500InternalServerError, "Ocorreu um erro inesperado. Informe o traceId ao suporte."),
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            LogHandled(logger, exception.GetType().Name, status, exception.Message);
        }

        var problem = new ProblemDetails { Status = status, Detail = detail };

        if (environment.IsDevelopment() && status >= StatusCodes.Status500InternalServerError)
        {
            problem.Extensions["exception"] = exception.ToString();
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Erro não tratado em {Method} {Path}.")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{ExceptionType} convertida em {Status}: {Message}")]
    private static partial void LogHandled(ILogger logger, string exceptionType, int status, string message);
}
