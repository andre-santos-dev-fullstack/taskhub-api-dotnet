using TaskHub.Domain.Projects;
using TaskHub.Domain.Tasks;
using TaskHub.Domain.Tasks.Prioritization;

namespace TaskHub.Tests.Domain;

/// <summary>Instante fixo e construtores de objetos válidos, para cada teste variar só o que importa.</summary>
internal static class DomainTestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    public static IPriorityStrategy[] AllStrategies() =>
        [new LowPriorityStrategy(), new MediumPriorityStrategy(), new HighPriorityStrategy()];

    public static Project NewProject() => Project.Create("TaskHub", "Projeto de portfólio", Guid.NewGuid(), Now);

    public static TaskItem NewTask(
        Project? project = null,
        TaskPriority priority = TaskPriority.Medium,
        DateTimeOffset? dueDate = null) =>
        TaskItem.Create(project ?? NewProject(), "Escrever testes", null, priority, dueDate, Now);

    /// <summary>Leva uma tarefa nova até o status pedido pelo caminho válido mais curto.</summary>
    public static TaskItem TaskWithStatus(TaskItemStatus status)
    {
        var task = NewTask();

        switch (status)
        {
            case TaskItemStatus.InProgress:
                task.ChangeStatus(TaskItemStatus.InProgress, Now);
                break;
            case TaskItemStatus.Done:
                task.ChangeStatus(TaskItemStatus.InProgress, Now);
                task.ChangeStatus(TaskItemStatus.Done, Now);
                break;
            case TaskItemStatus.Cancelled:
                task.ChangeStatus(TaskItemStatus.Cancelled, Now);
                break;
        }

        return task;
    }
}
