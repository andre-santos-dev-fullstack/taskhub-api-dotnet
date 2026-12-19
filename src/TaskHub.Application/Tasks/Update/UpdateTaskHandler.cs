using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;

namespace TaskHub.Application.Tasks.Update;

public sealed class UpdateTaskHandler(
    TaskAccessService access,
    IUnitOfWork unitOfWork,
    IValidator<UpdateTaskRequest> validator,
    TaskResponseMapper mapper,
    TimeProvider clock)
{
    public async Task<Result<TaskResponse>> HandleAsync(
        Guid projectId,
        Guid taskId,
        UpdateTaskRequest request,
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

        var updated = DomainOperation.Run(() =>
            task.Value.UpdateDetails(request.Title, request.Description, request.DueDate, clock.GetUtcNow()));

        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.ToResponse(task.Value);
    }
}
