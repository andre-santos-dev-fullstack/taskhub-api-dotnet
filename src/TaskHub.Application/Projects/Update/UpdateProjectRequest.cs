using FluentValidation;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Projects.Update;

/// <summary>Substituição completa dos campos editáveis do projeto (semântica de PUT).</summary>
public sealed record UpdateProjectRequest(string Name, string? Description, ProjectStatus Status);

public sealed class UpdateProjectRequestValidator : AbstractValidator<UpdateProjectRequest>
{
    public UpdateProjectRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Project.NameMaxLength);
        RuleFor(x => x.Description).MaximumLength(Project.DescriptionMaxLength);
        RuleFor(x => x.Status).IsInEnum();
    }
}
