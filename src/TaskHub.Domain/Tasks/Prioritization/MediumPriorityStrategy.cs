namespace TaskHub.Domain.Tasks.Prioritization;

/// <summary>
/// Média prioridade: a urgência cresce linearmente na última semana antes do prazo e
/// dá um salto quando ele vence.
/// </summary>
public sealed class MediumPriorityStrategy : IPriorityStrategy
{
    private const int BaseScore = 20;
    private const int PointsPerDay = 2;
    private const int OverdueBonus = 30;
    private static readonly TimeSpan Window = TimeSpan.FromDays(7);

    public TaskPriority Priority => TaskPriority.Medium;

    public int CalculateUrgencyScore(DateTimeOffset? dueDate, DateTimeOffset now)
    {
        if (dueDate is null)
        {
            return BaseScore;
        }

        var remaining = dueDate.Value - now;

        if (remaining < TimeSpan.Zero)
        {
            return BaseScore + OverdueBonus;
        }

        if (remaining >= Window)
        {
            return BaseScore;
        }

        // Dias já consumidos da janela: 0 com 7 dias restantes, 7 no próprio dia do prazo.
        var daysIntoWindow = Window.Days - (int)Math.Ceiling(remaining.TotalDays);
        return BaseScore + (daysIntoWindow * PointsPerDay);
    }
}
