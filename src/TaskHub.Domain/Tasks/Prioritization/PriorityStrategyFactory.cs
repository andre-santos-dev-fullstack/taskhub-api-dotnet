using System.Collections.Frozen;

namespace TaskHub.Domain.Tasks.Prioritization;

/// <summary>
/// Factory Pattern: entrega a estratégia correspondente a uma <see cref="TaskPriority"/>.
/// </summary>
/// <remarks>
/// Justificativa: a prioridade só é conhecida em tempo de execução, a partir do dado da tarefa.
/// Sem a factory, cada consumidor teria um <c>switch</c> sobre o enum, e cada nova prioridade
/// obrigaria a editar todos eles. Aqui as estratégias chegam por injeção de dependência
/// (<c>IEnumerable&lt;IPriorityStrategy&gt;</c>), então a factory não conhece nenhuma classe
/// concreta e também não muda quando uma estratégia é adicionada.
/// <para>
/// A validação acontece no construtor, de propósito: uma prioridade sem estratégia, ou com duas,
/// derruba a aplicação na inicialização, em vez de falhar na primeira requisição que a usar.
/// </para>
/// </remarks>
public sealed class PriorityStrategyFactory
{
    private readonly FrozenDictionary<TaskPriority, IPriorityStrategy> _strategies;

    /// <exception cref="InvalidOperationException">
    /// Há prioridade sem estratégia ou com mais de uma estratégia registrada.
    /// </exception>
    public PriorityStrategyFactory(IEnumerable<IPriorityStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);

        var byPriority = new Dictionary<TaskPriority, IPriorityStrategy>();

        foreach (var strategy in strategies)
        {
            if (!byPriority.TryAdd(strategy.Priority, strategy))
            {
                throw new InvalidOperationException(
                    $"Mais de uma estratégia registrada para a prioridade {strategy.Priority}.");
            }
        }

        var missing = Enum.GetValues<TaskPriority>().Where(p => !byPriority.ContainsKey(p)).ToList();

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Prioridades sem estratégia registrada: {string.Join(", ", missing)}.");
        }

        _strategies = byPriority.ToFrozenDictionary();
    }

    public IPriorityStrategy GetStrategy(TaskPriority priority) =>
        _strategies.TryGetValue(priority, out var strategy)
            ? strategy
            : throw new ArgumentOutOfRangeException(nameof(priority), priority, "Prioridade desconhecida.");
}
