using FluentValidation;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Projects.Create;

public sealed record CreateProjectRequest(string Name, string? Description);

public sealed class CreateProjectRequestValidator : AbstractValidator<CreateProjectRequest>
{
    public CreateProjectRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Project.NameMaxLength);
        RuleFor(x => x.Description).MaximumLength(Project.DescriptionMaxLength);
    }
}
