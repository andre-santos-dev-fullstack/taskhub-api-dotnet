using FluentValidation;
using TaskHub.Application.Common.Pagination;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Projects.List;

public enum ProjectSortField
{
    CreatedAt,
    UpdatedAt,
    Name,
}

/// <summary>Filtros, ordenação e paginação da listagem de projetos.</summary>
/// <remarks>
/// Propriedades com valor padrão, e não construtor posicional, para que a Api faça o binding direto
/// da query string e o cliente envie apenas os parâmetros que quiser.
/// </remarks>
public sealed record ListProjectsQuery
{
    public int Page { get; init; } = Paging.DefaultPage;

    public int PageSize { get; init; } = Paging.DefaultPageSize;

    public ProjectStatus? Status { get; init; }

    /// <summary>Trecho procurado no nome, sem diferenciar maiúsculas.</summary>
    public string? Search { get; init; }

    public ProjectSortField SortBy { get; init; } = ProjectSortField.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}

public sealed class ListProjectsQueryValidator : AbstractValidator<ListProjectsQuery>
{
    public ListProjectsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Search).MaximumLength(Project.NameMaxLength);
        RuleFor(x => x.SortBy).IsInEnum();
        RuleFor(x => x.SortDirection).IsInEnum();
    }
}
