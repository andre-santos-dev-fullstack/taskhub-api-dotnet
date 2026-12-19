using TaskHub.Application.Common.Results;

namespace TaskHub.Application.Tasks.GetById;

public sealed class GetTaskByIdHandler(TaskAccessService access, TaskResponseMapper mapper)
{
    public async Task<Result<TaskResponse>> HandleAsync(Guid projectId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await access.GetAccessibleAsync(projectId, taskId, cancellationToken);

        return task.IsFailure ? task.Error : mapper.ToResponse(task.Value);
    }
}
