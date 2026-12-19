namespace TaskHub.Domain.Exceptions;

/// <summary>A transição de status pedida não está entre as permitidas.</summary>
public sealed class InvalidStatusTransitionException : BusinessRuleException
{
    public InvalidStatusTransitionException(string from, string to)
        : base($"Transição de status inválida: {from} → {to}.")
    {
        From = from;
        To = to;
    }

    public string From { get; }

    public string To { get; }
}
