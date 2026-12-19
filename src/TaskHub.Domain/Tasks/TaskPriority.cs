namespace TaskHub.Domain.Tasks;

/// <summary>
/// Prioridade da tarefa. Cada valor tem uma estratégia de urgência correspondente; a
/// <see cref="Prioritization.PriorityStrategyFactory"/> recusa ser criada se algum valor
/// ficar sem estratégia.
/// </summary>
public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
}
