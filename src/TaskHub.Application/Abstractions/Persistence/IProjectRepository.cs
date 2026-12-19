using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Projects.List;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Abstractions.Persistence;

/// <summary>Acesso aos projetos. Registros excluídos logicamente nunca são devolvidos.</summary>
public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Lista paginada com filtros e ordenação aplicados no banco.</summary>
    /// <param name="query">Filtros, ordenação e página pedidos pelo cliente.</param>
    /// <param name="ownerId">Restringe aos projetos deste dono; <c>null</c> lista de todos (Admin).</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    Task<PagedResult<Project>> ListAsync(ListProjectsQuery query, Guid? ownerId, CancellationToken cancellationToken);

    void Add(Project project);
}
