using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Projects.Update;

/// <summary>Atualiza nome, descrição e status de um projeto acessível ao usuário.</summary>
public sealed class UpdateProjectHandler(
    ProjectAccessService access,
    IUnitOfWork unitOfWork,
    IValidator<UpdateProjectRequest> validator,
    TimeProvider clock)
{
    public async Task<Result<ProjectResponse>> HandleAsync(
        Guid projectId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var accessible = await access.GetAccessibleAsync(projectId, cancellationToken);

        if (accessible.IsFailure)
        {
            return accessible.Error;
        }

        var project = accessible.Value;
        var now = clock.GetUtcNow();

        var updated = DomainOperation.Run(() =>
        {
            project.Update(request.Name, request.Description, now);

            // O status muda por métodos de intenção do domínio; o DTO só diz o estado desejado.
            if (request.Status == ProjectStatus.Archived)
            {
                project.Archive(now);
            }
            else
            {
                project.Reactivate(now);
            }
        });

        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return project.ToResponse();
    }
}
