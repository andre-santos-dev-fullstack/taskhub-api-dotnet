using System.Diagnostics.CodeAnalysis;

namespace TaskHub.Application.Common.Results;

/// <summary>Categoria da falha; a Api traduz cada uma para um status HTTP.</summary>
public enum ErrorType
{
    /// <summary>Entrada inválida (400).</summary>
    Validation,

    /// <summary>Recurso inexistente ou excluído (404).</summary>
    NotFound,

    /// <summary>Identidade não comprovada, como credenciais inválidas (401).</summary>
    Unauthorized,

    /// <summary>Identidade conhecida, mas sem permissão sobre o recurso (403).</summary>
    Forbidden,

    /// <summary>Operação válida em formato, mas proibida pelo estado atual (409).</summary>
    Conflict,
}

/// <summary>Descrição de uma falha esperada de um caso de uso.</summary>
/// <param name="Code">Identificador estável e legível por máquina, como <c>project.not_found</c>.</param>
/// <param name="Message">Mensagem para o cliente.</param>
/// <param name="Type">Categoria da falha.</param>
[SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "Nome idiomático do Result Pattern; a biblioteca não é consumida por VB.NET.")]
public sealed record Error(string Code, string Message, ErrorType Type)
{
    private static readonly IReadOnlyDictionary<string, string[]> NoFieldErrors = new Dictionary<string, string[]>();

    /// <summary>Erros por campo, preenchidos apenas em falhas de validação de entrada.</summary>
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; init; } = NoFieldErrors;

    public static Error Validation(IDictionary<string, string[]> fieldErrors) =>
        new("validation_failed", "Um ou mais campos são inválidos.", ErrorType.Validation)
        {
            FieldErrors = new Dictionary<string, string[]>(fieldErrors),
        };

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
}
