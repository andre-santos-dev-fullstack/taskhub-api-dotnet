using FluentValidation;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Tasks.ChangePriority;

public sealed record ChangeTaskPriorityRequest(TaskPriority Priority);

public sealed class ChangeTaskPriorityRequestValidator : AbstractValidator<ChangeTaskPriorityRequest>
{
    public ChangeTaskPriorityRequestValidator()
    {
        RuleFor(x => x.Priority).IsInEnum();
    }
}
