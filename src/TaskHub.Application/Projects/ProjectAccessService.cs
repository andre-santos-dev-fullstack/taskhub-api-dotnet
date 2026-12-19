using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Results;
using TaskHub.Domain.Projects;

namespace TaskHub.Application.Projects;

/// <summary>
/// Carrega um projeto já verificando se o usuário atual pode acessá-lo.
/// </summary>
/// <remarks>
/// A regra de acesso vale para projetos e para tarefas, porque a tarefa herda a permissão do seu
/// projeto. Concentrá-la aqui (Single Responsibility) evita que algum dos casos de uso esqueça a
/// checagem. Regra: o dono acessa; o Admin acessa qualquer projeto.
/// </remarks>
public sealed class ProjectAccessService(IProjectRepository projects, ICurrentUser currentUser)
{
    /// <returns>
    /// O projeto; <see cref="ErrorType.NotFound"/> se não existe ou foi excluído;
    /// <see cref="ErrorType.Forbidden"/> se pertence a outro usuário.
    /// </returns>
    public async Task<Result<Project>> GetAccessibleAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(projectId, cancellationToken);

        if (project is null)
        {
            return ProjectErrors.NotFound(projectId);
        }

        if (!currentUser.IsAdmin && !project.IsOwnedBy(currentUser.UserId))
        {
            return ProjectErrors.Forbidden(projectId);
        }

        return project;
    }
}
