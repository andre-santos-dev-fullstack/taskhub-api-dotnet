namespace TaskHub.Domain.Tasks;

/// <summary>
/// Ciclo de vida da tarefa. As transições permitidas ficam em <see cref="TaskStatusTransitions"/>.
/// </summary>
/// <remarks>Não se chama <c>TaskStatus</c> para não colidir com <c>System.Threading.Tasks.TaskStatus</c>.</remarks>
public enum TaskItemStatus
{
    Todo = 0,
    InProgress = 1,
    Done = 2,
    Cancelled = 3,
}
