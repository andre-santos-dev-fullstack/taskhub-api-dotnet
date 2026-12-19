namespace TaskHub.Domain.Tasks.Prioritization;

/// <summary>
/// Baixa prioridade: urgência fixa, que só sobe um degrau quando o prazo vence.
/// A proximidade do prazo é ignorada de propósito: tarefa de baixa prioridade não deve
/// furar a fila antes de vencer.
/// </summary>
public sealed class LowPriorityStrategy : IPriorityStrategy
{
    private const int BaseScore = 10;
    private const int OverdueBonus = 10;

    public TaskPriority Priority => TaskPriority.Low;

    public int CalculateUrgencyScore(DateTimeOffset? dueDate, DateTimeOffset now) =>
        dueDate < now ? BaseScore + OverdueBonus : BaseScore;
}
