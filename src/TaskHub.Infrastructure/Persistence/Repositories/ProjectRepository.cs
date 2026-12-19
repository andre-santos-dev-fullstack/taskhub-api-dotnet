using Microsoft.EntityFrameworkCore;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Projects.List;
using TaskHub.Domain.Projects;

namespace TaskHub.Infrastructure.Persistence.Repositories;

internal sealed class ProjectRepository(TaskHubDbContext dbContext) : IProjectRepository
{
    /// <summary>Entidade rastreada: o caso de uso pode alterá-la e confirmar pela Unit of Work.</summary>
    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Projects.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<PagedResult<Project>> ListAsync(ListProjectsQuery query, Guid? ownerId, CancellationToken cancellationToken)
    {
        // Somente leitura: sem rastreamento, o EF não guarda cópia das entidades para detectar mudanças.
        var projects = dbContext.Projects.AsNoTracking();

        if (ownerId is { } owner)
        {
            projects = projects.Where(p => p.OwnerId == owner);
        }

        if (query.Status is { } status)
        {
            projects = projects.Where(p => p.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = QueryableExtensions.ContainsPattern(query.Search);
            projects = projects.Where(p => EF.Functions.ILike(p.Name, pattern, QueryableExtensions.LikeEscapeCharacter));
        }

        return Sort(projects, query.SortBy, query.SortDirection)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public void Add(Project project) => dbContext.Projects.Add(project);

    // O Id como critério de desempate deixa a ordem total e estável: sem ele, registros com o mesmo
    // valor de ordenação podem trocar de página entre uma requisição e outra.
    private static IQueryable<Project> Sort(IQueryable<Project> projects, ProjectSortField field, SortDirection direction)
    {
        var ascending = direction == SortDirection.Asc;

        var ordered = field switch
        {
            ProjectSortField.Name => ascending ? projects.OrderBy(p => p.Name) : projects.OrderByDescending(p => p.Name),
            ProjectSortField.UpdatedAt => ascending ? projects.OrderBy(p => p.UpdatedAt) : projects.OrderByDescending(p => p.UpdatedAt),
            _ => ascending ? projects.OrderBy(p => p.CreatedAt) : projects.OrderByDescending(p => p.CreatedAt),
        };

        return ascending ? ordered.ThenBy(p => p.Id) : ordered.ThenByDescending(p => p.Id);
    }
}
