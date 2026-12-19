namespace TaskHub.Domain.Tasks.Prioritization;

/// <summary>
/// Alta prioridade: a urgência sobe em degraus (uma semana, 48 horas, vencida), cada um
/// maior que o anterior. Uma tarefa alta vencida fica no topo da fila.
/// </summary>
public sealed class HighPriorityStrategy : IPriorityStrategy
{
    private const int BaseScore = 40;
    private const int WithinWeekBonus = 20;
    private const int WithinTwoDaysBonus = 40;
    private const int OverdueBonus = 60;
    private static readonly TimeSpan Week = TimeSpan.FromDays(7);
    private static readonly TimeSpan TwoDays = TimeSpan.FromHours(48);

    public TaskPriority Priority => TaskPriority.High;

    public int CalculateUrgencyScore(DateTimeOffset? dueDate, DateTimeOffset now)
    {
        if (dueDate is null)
        {
            return BaseScore;
        }

        var remaining = dueDate.Value - now;

        return remaining switch
        {
            _ when remaining < TimeSpan.Zero => BaseScore + OverdueBonus,
            _ when remaining <= TwoDays => BaseScore + WithinTwoDaysBonus,
            _ when remaining <= Week => BaseScore + WithinWeekBonus,
            _ => BaseScore,
        };
    }
}
