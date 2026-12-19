using FluentValidation;
using TaskHub.Application.Common.Results;

namespace TaskHub.Application.Common.Validation;

internal static class ValidatorExtensions
{
    /// <summary>
    /// Valida a entrada e devolve a falha já no formato do Result Pattern, ou <c>null</c> se válida.
    /// </summary>
    /// <remarks>
    /// A validação roda dentro do caso de uso, não num filtro da Api: assim a regra vale para
    /// qualquer chamador, e os testes da Application exercitam o mesmo caminho da produção.
    /// </remarks>
    public static async Task<Error?> ValidateToErrorAsync<T>(
        this IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        return result.IsValid ? null : Error.Validation(result.ToDictionary());
    }
}
