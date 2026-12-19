using TaskHub.Application.Common.Results;

namespace TaskHub.Application.Projects.GetById;

public sealed class GetProjectByIdHandler(ProjectAccessService access)
{
    public async Task<Result<ProjectResponse>> HandleAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await access.GetAccessibleAsync(projectId, cancellationToken);

        return project.IsFailure ? project.Error : project.Value.ToResponse();
    }
}
