namespace TaskHub.Domain.Tasks.Prioritization;

/// <summary>
/// Consumidor das estratégias: calcula a urgência de uma tarefa.
/// </summary>
/// <remarks>
/// Depende só da factory e da interface <see cref="IPriorityStrategy"/>; não conhece nenhuma
/// estratégia concreta. É o ponto que demonstra o Open/Closed: adicionar uma prioridade não
/// altera esta classe. A regra de que tarefa encerrada não tem urgência fica aqui, e não
/// repetida em cada estratégia.
/// </remarks>
public sealed class TaskUrgencyCalculator(PriorityStrategyFactory strategies)
{
    public int Calculate(TaskItem task, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(task);

        return task.IsClosed
            ? 0
            : strategies.GetStrategy(task.Priority).CalculateUrgencyScore(task.DueDate, now);
    }
}
