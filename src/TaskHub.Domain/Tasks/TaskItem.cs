using TaskHub.Domain.Common;
using TaskHub.Domain.Exceptions;
using TaskHub.Domain.Projects;

namespace TaskHub.Domain.Tasks;

/// <summary>Tarefa de um projeto.</summary>
/// <remarks>
/// Chama-se <c>TaskItem</c> porque <c>Task</c> colidiria com <c>System.Threading.Tasks.Task</c>,
/// presente em todo código assíncrono. A tabela continua se chamando <c>tasks</c>.
/// <para>Regras:</para>
/// <list type="bullet">
/// <item>Só nasce a partir de um <see cref="Project"/> carregado, ativo e não excluído.</item>
/// <item>O prazo não pode estar no passado quando é definido.</item>
/// <item>O status muda apenas pelas transições de <see cref="TaskStatusTransitions"/>.</item>
/// <item>Tarefa concluída ou cancelada não aceita edição; é preciso reabri-la antes.</item>
/// </list>
/// </remarks>
public sealed class TaskItem : Entity
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 4000;

    private TaskItem()
    {
    }

    private TaskItem(
        Guid projectId,
        string title,
        string? description,
        TaskPriority priority,
        DateTimeOffset? dueDate,
        DateTimeOffset now)
        : base(now)
    {
        ProjectId = projectId;
        Title = title;
        Description = description;
        Priority = priority;
        DueDate = dueDate;
        Status = TaskItemStatus.Todo;
    }

    public Guid ProjectId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public TaskPriority Priority { get; private set; }

    public TaskItemStatus Status { get; private set; }

    public DateTimeOffset? DueDate { get; private set; }

    /// <summary>Concluída ou cancelada: fora do fluxo de trabalho.</summary>
    public bool IsClosed => Status is TaskItemStatus.Done or TaskItemStatus.Cancelled;

    /// <summary>Cria uma tarefa em <see cref="TaskItemStatus.Todo"/>.</summary>
    /// <remarks>
    /// Receber o <see cref="Project"/>, e não apenas seu Id, torna impossível, pelo próprio tipo,
    /// criar uma tarefa para um projeto inexistente: quem chama precisa tê-lo carregado.
    /// </remarks>
    /// <exception cref="EntityDeletedException">O projeto foi excluído.</exception>
    /// <exception cref="BusinessRuleException">O projeto está arquivado.</exception>
    /// <exception cref="DomainValidationException">Título, descrição, prioridade ou prazo inválidos.</exception>
    public static TaskItem Create(
        Project project,
        string title,
        string? description,
        TaskPriority priority,
        DateTimeOffset? dueDate,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(project);
        project.EnsureCanReceiveTasks();

        return new TaskItem(
            project.Id,
            Guard.Required(title, "Título", TitleMaxLength),
            Guard.Optional(description, "Descrição", DescriptionMaxLength),
            Guard.Defined(priority, "Prioridade"),
            ValidateNewDueDate(dueDate, now),
            now);
    }

    /// <summary>Atualiza título, descrição e prazo.</summary>
    /// <remarks>
    /// O prazo só é comparado com o presente se mudou: uma tarefa já atrasada pode ter o título
    /// corrigido sem que o cliente seja obrigado a inventar um novo prazo.
    /// </remarks>
    public void UpdateDetails(string title, string? description, DateTimeOffset? dueDate, DateTimeOffset now)
    {
        EnsureEditable();

        var normalizedDueDate = dueDate?.ToUniversalTime();

        Title = Guard.Required(title, "Título", TitleMaxLength);
        Description = Guard.Optional(description, "Descrição", DescriptionMaxLength);
        DueDate = normalizedDueDate == DueDate ? DueDate : ValidateNewDueDate(normalizedDueDate, now);
        Touch(now);
    }

    public void ChangePriority(TaskPriority priority, DateTimeOffset now)
    {
        EnsureEditable();
        Priority = Guard.Defined(priority, "Prioridade");
        Touch(now);
    }

    /// <summary>Move a tarefa para outro status, respeitando a máquina de estados.</summary>
    /// <remarks>Pedir o status atual não altera nada, para que repetir a requisição seja seguro.</remarks>
    /// <exception cref="InvalidStatusTransitionException">Transição não permitida.</exception>
    public void ChangeStatus(TaskItemStatus status, DateTimeOffset now)
    {
        EnsureNotDeleted();
        Guard.Defined(status, "Status");

        if (Status == status)
        {
            return;
        }

        if (!TaskStatusTransitions.CanTransition(Status, status))
        {
            throw new InvalidStatusTransitionException(Status.ToString(), status.ToString());
        }

        Status = status;
        Touch(now);
    }

    private void EnsureEditable()
    {
        EnsureNotDeleted();

        if (IsClosed)
        {
            throw new BusinessRuleException($"Tarefa com status {Status} não pode ser editada; reabra-a antes.");
        }
    }

    private static DateTimeOffset? ValidateNewDueDate(DateTimeOffset? dueDate, DateTimeOffset now)
    {
        if (dueDate is null)
        {
            return null;
        }

        var utc = dueDate.Value.ToUniversalTime();

        return utc < now
            ? throw new DomainValidationException("O prazo não pode estar no passado.")
            : utc;
    }
}
