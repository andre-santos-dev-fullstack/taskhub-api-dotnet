using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;
using TaskHub.Application.Projects;

namespace TaskHub.Application.Tasks.List;

/// <summary>Lista as tarefas de um projeto acessível ao usuário.</summary>
public sealed class ListTasksHandler(
    ProjectAccessService projectAccess,
    ITaskRepository tasks,
    IValidator<ListTasksQuery> validator,
    TaskResponseMapper mapper)
{
    public async Task<Result<PagedResult<TaskResponse>>> HandleAsync(
        Guid projectId,
        ListTasksQuery query,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(query, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var project = await projectAccess.GetAccessibleAsync(projectId, cancellationToken);

        if (project.IsFailure)
        {
            return project.Error;
        }

        var page = await tasks.ListAsync(projectId, query, cancellationToken);

        return page.Map(mapper.ToResponse);
    }
}
