using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Projects;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Tasks;

/// <summary>
/// Carrega uma tarefa passando antes pela verificação de acesso ao projeto.
/// </summary>
/// <remarks>
/// A ordem importa: primeiro o projeto (que decide 404 ou 403), depois a tarefa daquele projeto.
/// Assim um usuário sem acesso ao projeto recebe 403 sem descobrir se a tarefa existe.
/// </remarks>
public sealed class TaskAccessService(ProjectAccessService projectAccess, ITaskRepository tasks)
{
    public async Task<Result<TaskItem>> GetAccessibleAsync(Guid projectId, Guid taskId, CancellationToken cancellationToken)
    {
        var project = await projectAccess.GetAccessibleAsync(projectId, cancellationToken);

        if (project.IsFailure)
        {
            return project.Error;
        }

        var task = await tasks.GetByIdAsync(projectId, taskId, cancellationToken);

        return task is null ? TaskErrors.NotFound(taskId) : task;
    }
}
