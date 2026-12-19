using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;

namespace TaskHub.Application.Projects.List;

/// <summary>Lista os projetos visíveis ao usuário: os próprios, ou todos para Admin.</summary>
public sealed class ListProjectsHandler(
    IProjectRepository projects,
    ICurrentUser currentUser,
    IValidator<ListProjectsQuery> validator)
{
    public async Task<Result<PagedResult<ProjectResponse>>> HandleAsync(ListProjectsQuery query, CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(query, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        Guid? ownerFilter = currentUser.IsAdmin ? null : currentUser.UserId;
        var page = await projects.ListAsync(query, ownerFilter, cancellationToken);

        return page.Map(project => project.ToResponse());
    }
}
