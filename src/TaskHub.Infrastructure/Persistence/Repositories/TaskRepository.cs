using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Tasks.List;
using TaskHub.Domain.Tasks;

namespace TaskHub.Infrastructure.Persistence.Repositories;

internal sealed class TaskRepository(TaskHubDbContext dbContext) : ITaskRepository
{
    public Task<TaskItem?> GetByIdAsync(Guid projectId, Guid taskId, CancellationToken cancellationToken) =>
        dbContext.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == projectId, cancellationToken);

    public Task<PagedResult<TaskItem>> ListAsync(Guid projectId, ListTasksQuery query, CancellationToken cancellationToken)
    {
        var tasks = dbContext.Tasks.AsNoTracking().Where(t => t.ProjectId == projectId);

        if (query.Status is { } status)
        {
            tasks = tasks.Where(t => t.Status == status);
        }

        if (query.Priority is { } priority)
        {
            tasks = tasks.Where(t => t.Priority == priority);
        }

        if (query.DueBefore is { } dueBefore)
        {
            var limit = dueBefore.ToUniversalTime();
            tasks = tasks.Where(t => t.DueDate != null && t.DueDate <= limit);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = QueryableExtensions.ContainsPattern(query.Search);
            tasks = tasks.Where(t => EF.Functions.ILike(t.Title, pattern, QueryableExtensions.LikeEscapeCharacter));
        }

        return Sort(tasks, query.SortBy, query.SortDirection)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public void Add(TaskItem task) => dbContext.Tasks.Add(task);

    private static IQueryable<TaskItem> Sort(IQueryable<TaskItem> tasks, TaskSortField field, SortDirection direction)
    {
        var ascending = direction == SortDirection.Asc;

        var ordered = field switch
        {
            TaskSortField.Title => ascending ? tasks.OrderBy(t => t.Title) : tasks.OrderByDescending(t => t.Title),

            // Sem prazo vai para o fim em qualquer direção: "sem prazo" não é nem cedo nem tarde.
            TaskSortField.DueDate => ascending
                ? tasks.OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate)
                : tasks.OrderBy(t => t.DueDate == null).ThenByDescending(t => t.DueDate),

            // Os enums são gravados como texto, e ordenar pela coluna daria ordem alfabética
            // (High < Low < Medium). O CASE gerado a partir destas expressões ordena pela posição
            // do valor no enum.
            TaskSortField.Priority => ascending ? tasks.OrderBy(PriorityRank) : tasks.OrderByDescending(PriorityRank),
            TaskSortField.Status => ascending ? tasks.OrderBy(StatusRank) : tasks.OrderByDescending(StatusRank),

            _ => ascending ? tasks.OrderBy(t => t.CreatedAt) : tasks.OrderByDescending(t => t.CreatedAt),
        };

        return ascending ? ordered.ThenBy(t => t.Id) : ordered.ThenByDescending(t => t.Id);
    }

    private static readonly Expression<Func<TaskItem, int>> PriorityRank = RankBy(t => t.Priority);

    private static readonly Expression<Func<TaskItem, int>> StatusRank = RankBy(t => t.Status);

    /// <summary>
    /// Monta <c>CASE WHEN coluna = 'A' THEN 0 WHEN coluna = 'B' THEN 1 ... END</c> a partir dos
    /// próprios valores do enum. Gerar, em vez de escrever à mão, mantém o Open/Closed: uma
    /// prioridade nova já sai ordenada certo, sem editar este repositório.
    /// </summary>
    private static Expression<Func<TaskItem, int>> RankBy<TEnum>(Expression<Func<TaskItem, TEnum>> selector)
        where TEnum : struct, Enum
    {
        Expression body = Expression.Constant(0);

        foreach (var value in Enum.GetValues<TEnum>())
        {
            body = Expression.Condition(
                Expression.Equal(selector.Body, Expression.Constant(value)),
                Expression.Constant((int)(object)value),
                body);
        }

        return Expression.Lambda<Func<TaskItem, int>>(body, selector.Parameters);
    }
}
