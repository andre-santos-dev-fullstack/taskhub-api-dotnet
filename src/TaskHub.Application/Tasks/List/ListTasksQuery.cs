using FluentValidation;
using TaskHub.Application.Common.Pagination;
using TaskHub.Domain.Tasks;

namespace TaskHub.Application.Tasks.List;

public enum TaskSortField
{
    CreatedAt,
    DueDate,
    Priority,
    Title,
    Status,
}

/// <summary>Filtros, ordenação e paginação da listagem de tarefas de um projeto.</summary>
public sealed record ListTasksQuery
{
    public int Page { get; init; } = Paging.DefaultPage;

    public int PageSize { get; init; } = Paging.DefaultPageSize;

    public TaskItemStatus? Status { get; init; }

    public TaskPriority? Priority { get; init; }

    /// <summary>Trecho procurado no título, sem diferenciar maiúsculas.</summary>
    public string? Search { get; init; }

    /// <summary>Somente tarefas com prazo até este instante, inclusive.</summary>
    public DateTimeOffset? DueBefore { get; init; }

    public TaskSortField SortBy { get; init; } = TaskSortField.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}

public sealed class ListTasksQueryValidator : AbstractValidator<ListTasksQuery>
{
    public ListTasksQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Search).MaximumLength(TaskItem.TitleMaxLength);
        RuleFor(x => x.SortBy).IsInEnum();
        RuleFor(x => x.SortDirection).IsInEnum();
    }
}
