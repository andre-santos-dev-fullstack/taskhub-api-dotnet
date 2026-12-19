using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Tasks.List;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Abstractions.Persistence;

/// <summary>Acesso às tarefas. Registros excluídos logicamente nunca são devolvidos.</summary>
/// <remarks>
/// Toda consulta exige o <c>projectId</c>: uma tarefa só é alcançada através do seu projeto, e é no
/// projeto que se verifica a permissão. Isso impede ler a tarefa de outro usuário passando um
/// projeto próprio na rota e o Id de uma tarefa alheia.
/// </remarks>
public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(Guid projectId, Guid taskId, CancellationToken cancellationToken);

    Task<PagedResult<TaskItem>> ListAsync(Guid projectId, ListTasksQuery query, CancellationToken cancellationToken);

    void Add(TaskItem task);
}
