using TaskHub.Application.Common.Results;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Projects;

public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string? Description,
    Guid OwnerId,
    ProjectStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal static class ProjectMappings
{
    public static ProjectResponse ToResponse(this Project project) =>
        new(
            project.Id,
            project.Name,
            project.Description,
            project.OwnerId,
            project.Status,
            project.CreatedAt,
            project.UpdatedAt);
}

internal static class ProjectErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("project.not_found", $"Projeto {id} não encontrado.");

    public static Error Forbidden(Guid id) =>
        Error.Forbidden("project.forbidden", $"Sem permissão para acessar o projeto {id}.");
}
