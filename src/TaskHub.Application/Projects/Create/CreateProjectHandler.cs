using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Projects.Create;

/// <summary>Cria um projeto cujo dono é o usuário autenticado.</summary>
public sealed class CreateProjectHandler(
    IProjectRepository projects,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IValidator<CreateProjectRequest> validator,
    TimeProvider clock)
{
    public async Task<Result<ProjectResponse>> HandleAsync(CreateProjectRequest request, CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        // O dono vem do token, nunca do corpo da requisição.
        var created = DomainOperation.Run(() =>
            Project.Create(request.Name, request.Description, currentUser.UserId, clock.GetUtcNow()));

        if (created.IsFailure)
        {
            return created.Error;
        }

        projects.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return created.Value.ToResponse();
    }
}
