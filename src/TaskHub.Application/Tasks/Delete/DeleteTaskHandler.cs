using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;

namespace TaskHub.Application.Tasks.Delete;

/// <summary>Exclui logicamente uma tarefa.</summary>
public sealed class DeleteTaskHandler(TaskAccessService access, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<Result> HandleAsync(Guid projectId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await access.GetAccessibleAsync(projectId, taskId, cancellationToken);

        if (task.IsFailure)
        {
            return task.Error;
        }

        var deleted = DomainOperation.Run(() => task.Value.Delete(clock.GetUtcNow()));

        if (deleted.IsFailure)
        {
            return deleted;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
