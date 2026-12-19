using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;

namespace TaskHub.Application.Tasks.ChangeStatus;

/// <summary>Muda o status de uma tarefa; transição não permitida vira 409.</summary>
public sealed class ChangeTaskStatusHandler(
    TaskAccessService access,
    IUnitOfWork unitOfWork,
    IValidator<ChangeTaskStatusRequest> validator,
    TaskResponseMapper mapper,
    TimeProvider clock)
{
    public async Task<Result<TaskResponse>> HandleAsync(
        Guid projectId,
        Guid taskId,
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var task = await access.GetAccessibleAsync(projectId, taskId, cancellationToken);

        if (task.IsFailure)
        {
            return task.Error;
        }

        var changed = DomainOperation.Run(() => task.Value.ChangeStatus(request.Status, clock.GetUtcNow()));

        if (changed.IsFailure)
        {
            return changed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.ToResponse(task.Value);
    }
}
