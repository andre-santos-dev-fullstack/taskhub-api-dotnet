using FluentValidation;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Tasks.Update;

/// <summary>
/// Substitui título, descrição e prazo (semântica de PUT). Status e prioridade têm endpoints
/// próprios, porque cada mudança deles tem regra e intenção específicas.
/// </summary>
public sealed record UpdateTaskRequest(string Title, string? Description, DateTimeOffset? DueDate);

public sealed class UpdateTaskRequestValidator : AbstractValidator<UpdateTaskRequest>
{
    public UpdateTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(TaskItem.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(TaskItem.DescriptionMaxLength);
    }
}
