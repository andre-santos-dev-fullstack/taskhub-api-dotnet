namespace TaskHub.Domain.Exceptions;

/// <summary>Tentativa de operar sobre um registro excluído logicamente.</summary>
public sealed class EntityDeletedException : BusinessRuleException
{
    public EntityDeletedException(string entityName, Guid id)
        : base($"{entityName} {id} foi excluído e não aceita alterações.")
    {
        EntityName = entityName;
        Id = id;
    }

    public string EntityName { get; }

    public Guid Id { get; }
}
