using System.Diagnostics.CodeAnalysis;

namespace TaskHub.Application.Common.Results;

/// <summary>
/// Result Pattern: retorno de um caso de uso, que é sucesso ou uma <see cref="Results.Error"/>.
/// </summary>
/// <remarks>
/// Falhas esperadas (validação, recurso inexistente, sem permissão, conflito de regra) fazem
/// parte do contrato do caso de uso e por isso aparecem no tipo de retorno, em vez de exceções.
/// O chamador é obrigado a tratá-las, e o fluxo fica explícito. Exceções continuam reservadas
/// para o que é de fato inesperado (banco fora do ar, bug), tratado pelo middleware global da Api.
/// </remarks>
public class Result
{
    protected Result(Error? error)
    {
        Error = error;
    }

    /// <summary>Preenchido somente quando <see cref="IsFailure"/> é verdadeiro.</summary>
    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(null);

    /// <summary>Sucesso com valor; o tipo é inferido: <c>Result.Success(project)</c>.</summary>
    public static Result<T> Success<T>(T value) => new(value);

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static Result<T> Failure<T>(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(error);
    }

    /// <summary>Permite <c>return SomeErrors.NotFound(id);</c> dentro do caso de uso.</summary>
    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>Resultado de um caso de uso que produz um valor em caso de sucesso.</summary>
/// <typeparam name="T">Tipo do valor de sucesso.</typeparam>
/// <remarks>
/// As fábricas ficam na classe não genérica <see cref="Result"/> para que o tipo seja inferido na
/// chamada; aqui ficam só as conversões implícitas, que dispensam qualquer fábrica no uso comum.
/// </remarks>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T value)
        : base(null)
    {
        _value = value;
    }

    internal Result(Error error)
        : base(error)
    {
    }

    /// <exception cref="InvalidOperationException">Acessado num resultado de falha.</exception>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Resultado de falha ({Error.Code}) não possui valor.");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => Failure<T>(error);
}
