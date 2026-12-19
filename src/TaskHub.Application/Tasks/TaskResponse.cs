using TaskHub.Application.Common.Results;
using TaskHub.Domain.Tasks;
using TaskHub.Domain.Tasks.Prioritization;

namespace TaskHub.Application.Tasks;

/// <summary>Tarefa como exposta pela API.</summary>
/// <remarks>
/// <c>UrgencyScore</c> é calculado no momento da leitura pela estratégia da prioridade
/// (Strategy Pattern). Não é persistido, porque muda com o passar do tempo, mesmo sem a tarefa
/// ser alterada.
/// </remarks>
public sealed record TaskResponse(
    Guid Id,
    Guid ProjectId,
    string Title,
    string? Description,
    TaskPriority Priority,
    TaskItemStatus Status,
    DateTimeOffset? DueDate,
    int UrgencyScore,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Monta <see cref="TaskResponse"/>. É um serviço, e não um método de extensão como nos outros
/// mapeamentos, porque precisa de dependências: o calculador de urgência e o relógio.
/// </summary>
public sealed class TaskResponseMapper(TaskUrgencyCalculator urgency, TimeProvider clock)
{
    public TaskResponse ToResponse(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);

        return new TaskResponse(
            task.Id,
            task.ProjectId,
            task.Title,
            task.Description,
            task.Priority,
            task.Status,
            task.DueDate,
            urgency.Calculate(task, clock.GetUtcNow()),
            task.CreatedAt,
            task.UpdatedAt);
    }
}

internal static class TaskErrors
{
    public static Error NotFound(Guid id) => Error.NotFound("task.not_found", $"Tarefa {id} não encontrada.");
}
