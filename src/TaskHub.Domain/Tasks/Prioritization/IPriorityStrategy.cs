namespace TaskHub.Domain.Tasks.Prioritization;

/// <summary>
/// Strategy Pattern: algoritmo de urgência de uma prioridade.
/// </summary>
/// <remarks>
/// Cada prioridade escala de um jeito diferente conforme o prazo se aproxima; por isso cada uma é
/// um algoritmo próprio, e não apenas um peso numa tabela. Para criar uma nova prioridade
/// (por exemplo, <c>Critical</c>), basta adicionar o valor ao enum e uma classe que implemente
/// esta interface: nenhum consumidor muda (Open/Closed).
/// <para>
/// Os valores numéricos das estratégias são ilustrativos; o que importa é a ordenação que produzem.
/// </para>
/// </remarks>
public interface IPriorityStrategy
{
    /// <summary>Prioridade atendida por esta estratégia.</summary>
    TaskPriority Priority { get; }

    /// <summary>Pontuação de urgência: quanto maior, mais cedo a tarefa deve ser feita.</summary>
    /// <param name="dueDate">Prazo da tarefa, se houver.</param>
    /// <param name="now">Instante de referência, em UTC.</param>
    int CalculateUrgencyScore(DateTimeOffset? dueDate, DateTimeOffset now);
}
