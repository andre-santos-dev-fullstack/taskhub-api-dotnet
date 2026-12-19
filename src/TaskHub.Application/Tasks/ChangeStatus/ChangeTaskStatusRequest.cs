using FluentValidation;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Tasks.ChangeStatus;

public sealed record ChangeTaskStatusRequest(TaskItemStatus Status);

/// <summary>
/// Só confere que o valor existe no enum. Se a transição é permitida depende do status atual da
/// tarefa, e quem decide isso é a máquina de estados do domínio.
/// </summary>
public sealed class ChangeTaskStatusRequestValidator : AbstractValidator<ChangeTaskStatusRequest>
{
    public ChangeTaskStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
    }
}
