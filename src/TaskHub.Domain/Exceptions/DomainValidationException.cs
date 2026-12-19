namespace TaskHub.Domain.Exceptions;

/// <summary>Um valor recebido viola uma invariante da entidade.</summary>
public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string message)
        : base(message)
    {
    }
}
