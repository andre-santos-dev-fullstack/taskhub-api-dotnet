using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;
using TaskHub.Application.Projects;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Tasks.Create;

/// <summary>Cria uma tarefa num projeto acessível ao usuário.</summary>
/// <remarks>
/// Projeto inexistente ou excluído vira 404 já na verificação de acesso. Projeto arquivado é
/// recusado pelo próprio domínio, em <see cref="TaskItem.Create"/>, e vira 409.
/// </remarks>
public sealed class CreateTaskHandler(
    ProjectAccessService projectAccess,
    ITaskRepository tasks,
    IUnitOfWork unitOfWork,
    IValidator<CreateTaskRequest> validator,
    TaskResponseMapper mapper,
    TimeProvider clock)
{
    public async Task<Result<TaskResponse>> HandleAsync(
        Guid projectId,
        CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var project = await projectAccess.GetAccessibleAsync(projectId, cancellationToken);

        if (project.IsFailure)
        {
            return project.Error;
        }

        var created = DomainOperation.Run(() => TaskItem.Create(
            project.Value,
            request.Title,
            request.Description,
            request.Priority,
            request.DueDate,
            clock.GetUtcNow()));

        if (created.IsFailure)
        {
            return created.Error;
        }

        tasks.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.ToResponse(created.Value);
    }
}
