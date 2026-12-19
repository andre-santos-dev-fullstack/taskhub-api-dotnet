using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TaskHub.Application.Common.Results;

namespace TaskHub.Api.Controllers;

/// <summary>
/// Base dos controllers: converte o <see cref="Result"/> dos casos de uso em respostas HTTP.
/// </summary>
/// <remarks>
/// Os controllers são finos de propósito (Single Responsibility): recebem a requisição, chamam o
/// handler e traduzem o resultado. Não há regra de negócio aqui. Os handlers chegam por
/// <c>[FromServices]</c> em cada action, e não pelo construtor, para que cada requisição resolva
/// apenas o caso de uso que vai executar.
/// <para>
/// Sem <c>[Produces("application/json")]</c> de propósito: ele forçaria esse tipo também nas
/// respostas de erro, que precisam sair como <c>application/problem+json</c> (RFC 9457).
/// </para>
/// </remarks>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Versão da API embutida na rota (<c>/api/v1/...</c>).</summary>
    protected const string V1 = "api/v1";

    /// <summary>
    /// Traduz uma falha para ProblemDetails (RFC 9457), com o código de erro estável em
    /// <c>code</c>, para que o cliente decida pelo código e não pelo texto da mensagem.
    /// </summary>
    protected ObjectResult Problem(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var status = StatusCodeFor(error.Type);

        var problem = error.FieldErrors.Count > 0
            ? ProblemDetailsFactory.CreateValidationProblemDetails(HttpContext, ToModelState(error.FieldErrors), status, detail: error.Message)
            : ProblemDetailsFactory.CreateProblemDetails(HttpContext, status, detail: error.Message);

        problem.Extensions["code"] = error.Code;

        return new ObjectResult(problem) { StatusCode = status };
    }

    protected ActionResult<T> OkOrProblem<T>(Result<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    protected ActionResult NoContentOrProblem(Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? NoContent() : Problem(result.Error);
    }

    internal static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };

    // Chaves em camelCase, como os campos do JSON que o cliente enviou.
    private static ModelStateDictionary ToModelState(IReadOnlyDictionary<string, string[]> fieldErrors)
    {
        var modelState = new ModelStateDictionary();

        foreach (var (field, messages) in fieldErrors)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(field), message);
            }
        }

        return modelState;
    }
}
