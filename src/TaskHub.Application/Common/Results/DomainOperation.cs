using TaskHub.Domain.Exceptions;

namespace TaskHub.Application.Common.Results;

/// <summary>
/// Fronteira entre as exceções do domínio e o Result Pattern da Application.
/// </summary>
/// <remarks>
/// O domínio protege suas invariantes com exceções, porque uma entidade não pode ficar em estado
/// inválido nem por um instante. A Application converte essas exceções em <see cref="Error"/>
/// aqui, num único lugar, para que nenhuma escape de um caso de uso e o mapeamento
/// exceção → tipo de falha não se repita em cada handler.
/// </remarks>
internal static class DomainOperation
{
    public static Result Run(Action operation)
    {
        try
        {
            operation();
            return Result.Success();
        }
        catch (DomainException exception)
        {
            return ToError(exception);
        }
    }

    public static Result<T> Run<T>(Func<T> operation)
    {
        try
        {
            return Result.Success(operation());
        }
        catch (DomainException exception)
        {
            return ToError(exception);
        }
    }

    // A ordem importa: as especializações vêm antes de BusinessRuleException.
    internal static Error ToError(DomainException exception) => exception switch
    {
        DomainValidationException => Error.Validation("domain.validation", exception.Message),
        InvalidStatusTransitionException => Error.Conflict("task.invalid_status_transition", exception.Message),
        EntityDeletedException => Error.Conflict("entity.deleted", exception.Message),
        BusinessRuleException => Error.Conflict("business_rule.violation", exception.Message),
        _ => Error.Conflict("domain.error", exception.Message),
    };
}
