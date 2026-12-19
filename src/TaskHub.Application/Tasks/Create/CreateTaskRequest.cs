using FluentValidation;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Tasks.Create;

public sealed record CreateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority = TaskPriority.Medium,
    DateTimeOffset? DueDate = null);

/// <summary>
/// Valida formato. A regra "prazo não pode estar no passado" fica no domínio, porque depende do
/// instante atual e precisa valer também para quem cria a tarefa sem passar por aqui.
/// </summary>
public sealed class CreateTaskRequestValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(TaskItem.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(TaskItem.DescriptionMaxLength);
        RuleFor(x => x.Priority).IsInEnum();
    }
}
