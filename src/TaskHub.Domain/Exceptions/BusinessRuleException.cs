namespace TaskHub.Domain.Exceptions;

/// <summary>A operação é proibida pelo estado atual da entidade.</summary>
public class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message)
        : base(message)
    {
    }
}
