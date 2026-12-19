using System.Collections.Frozen;

namespace TaskHub.Domain.Tasks;

/// <summary>
/// Máquina de estados da tarefa, declarada como tabela.
/// </summary>
/// <remarks>
/// <code>
/// Todo       → InProgress, Cancelled
/// InProgress → Todo, Done, Cancelled
/// Done       → InProgress   (reabrir)
/// Cancelled  → Todo         (restaurar)
/// </code>
/// Uma tabela em vez de <c>if</c>s espalhados deixa a regra inteira visível num só lugar, e
/// mudar o fluxo é editar dados, não lógica. Uma tarefa concluída não volta direto para
/// <see cref="TaskItemStatus.Todo"/>: reabrir significa retomar o trabalho.
/// </remarks>
public static class TaskStatusTransitions
{
    private static readonly FrozenDictionary<TaskItemStatus, FrozenSet<TaskItemStatus>> Allowed =
        new Dictionary<TaskItemStatus, FrozenSet<TaskItemStatus>>
        {
            [TaskItemStatus.Todo] = new[] { TaskItemStatus.InProgress, TaskItemStatus.Cancelled }.ToFrozenSet(),
            [TaskItemStatus.InProgress] = new[] { TaskItemStatus.Todo, TaskItemStatus.Done, TaskItemStatus.Cancelled }.ToFrozenSet(),
            [TaskItemStatus.Done] = new[] { TaskItemStatus.InProgress }.ToFrozenSet(),
            [TaskItemStatus.Cancelled] = new[] { TaskItemStatus.Todo }.ToFrozenSet(),
        }.ToFrozenDictionary();

    public static bool CanTransition(TaskItemStatus from, TaskItemStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    /// <summary>Destinos válidos a partir de um status; útil em mensagens de erro e na interface.</summary>
    public static IReadOnlySet<TaskItemStatus> AllowedFrom(TaskItemStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : FrozenSet<TaskItemStatus>.Empty;
}
