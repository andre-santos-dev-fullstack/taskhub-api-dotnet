using TaskHub.Domain.Common;
using TaskHub.Domain.Exceptions;

namespace TaskHub.Domain.Projects;

/// <summary>Projeto que agrupa tarefas e pertence a um único usuário.</summary>
public sealed class Project : Entity
{
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 2000;

    private Project()
    {
    }

    private Project(string name, string? description, Guid ownerId, DateTimeOffset now)
        : base(now)
    {
        Name = name;
        Description = description;
        OwnerId = ownerId;
        Status = ProjectStatus.Active;
    }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    /// <summary>Proprietário; é quem pode alterar o projeto e suas tarefas.</summary>
    public Guid OwnerId { get; private set; }

    public ProjectStatus Status { get; private set; }

    /// <summary>Cria um projeto ativo.</summary>
    /// <exception cref="DomainValidationException">Nome, descrição ou proprietário inválidos.</exception>
    public static Project Create(string name, string? description, Guid ownerId, DateTimeOffset now) =>
        new(
            Guard.Required(name, "Nome", NameMaxLength),
            Guard.Optional(description, "Descrição", DescriptionMaxLength),
            Guard.NotEmpty(ownerId, "Proprietário"),
            now);

    public void Update(string name, string? description, DateTimeOffset now)
    {
        EnsureNotDeleted();
        Name = Guard.Required(name, "Nome", NameMaxLength);
        Description = Guard.Optional(description, "Descrição", DescriptionMaxLength);
        Touch(now);
    }

    /// <summary>Arquiva o projeto. Idempotente: arquivar um projeto já arquivado não altera nada.</summary>
    public void Archive(DateTimeOffset now) => ChangeStatus(ProjectStatus.Archived, now);

    /// <summary>Reativa um projeto arquivado. Idempotente.</summary>
    public void Reactivate(DateTimeOffset now) => ChangeStatus(ProjectStatus.Active, now);

    /// <summary>
    /// Verifica a propriedade. A decisão de autorização (dono ou Admin) é da Application;
    /// o domínio só responde à pergunta de fato.
    /// </summary>
    public bool IsOwnedBy(Guid userId) => OwnerId == userId;

    /// <summary>
    /// Pré-condição para criar tarefas: o projeto precisa existir de fato (não excluído)
    /// e estar ativo.
    /// </summary>
    /// <exception cref="EntityDeletedException">O projeto foi excluído.</exception>
    /// <exception cref="BusinessRuleException">O projeto está arquivado.</exception>
    internal void EnsureCanReceiveTasks()
    {
        EnsureNotDeleted();

        if (Status == ProjectStatus.Archived)
        {
            throw new BusinessRuleException("Projeto arquivado não aceita novas tarefas.");
        }
    }

    private void ChangeStatus(ProjectStatus status, DateTimeOffset now)
    {
        EnsureNotDeleted();

        if (Status == status)
        {
            return;
        }

        Status = status;
        Touch(now);
    }
}
