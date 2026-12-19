using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;

namespace TaskHub.Application.Tasks.ChangePriority;

/// <summary>Muda a prioridade; a resposta já traz a urgência recalculada pela nova estratégia.</summary>
public sealed class ChangeTaskPriorityHandler(
    TaskAccessService access,
    IUnitOfWork unitOfWork,
    IValidator<ChangeTaskPriorityRequest> validator,
    TaskResponseMapper mapper,
    TimeProvider clock)
{
    public async Task<Result<TaskResponse>> HandleAsync(
        Guid projectId,
        Guid taskId,
        ChangeTaskPriorityRequest request,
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

        var changed = DomainOperation.Run(() => task.Value.ChangePriority(request.Priority, clock.GetUtcNow()));

        if (changed.IsFailure)
        {
            return changed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.ToResponse(task.Value);
    }
}
