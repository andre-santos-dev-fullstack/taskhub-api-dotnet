namespace TaskHub.Domain.Exceptions;

/// <summary>
/// Raiz das exceções de domínio.
/// </summary>
/// <remarks>
/// Hierarquia:
/// <list type="bullet">
/// <item><see cref="DomainValidationException"/>: dado que viola uma invariante (vira HTTP 400).</item>
/// <item><see cref="BusinessRuleException"/>: operação válida em formato, mas proibida pelo
/// estado atual (vira HTTP 409), com as especializações
/// <see cref="InvalidStatusTransitionException"/> e <see cref="EntityDeletedException"/>.</item>
/// </list>
/// A Application converte essas exceções em <c>Result</c>; elas nunca chegam cruas ao cliente.
/// </remarks>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }
}
