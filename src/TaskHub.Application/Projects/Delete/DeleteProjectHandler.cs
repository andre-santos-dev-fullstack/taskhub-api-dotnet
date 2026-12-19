using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Results;

namespace TaskHub.Application.Projects.Delete;

/// <summary>Exclui logicamente um projeto.</summary>
/// <remarks>
/// As tarefas do projeto não são marcadas uma a uma: como toda tarefa só é alcançada através do
/// projeto (veja <c>ITaskRepository</c>), excluir o projeto já as torna inacessíveis, e o dado
/// fica preservado caso a exclusão precise ser revertida.
/// </remarks>
public sealed class DeleteProjectHandler(ProjectAccessService access, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<Result> HandleAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var accessible = await access.GetAccessibleAsync(projectId, cancellationToken);

        if (accessible.IsFailure)
        {
            return accessible.Error;
        }

        var deleted = DomainOperation.Run(() => accessible.Value.Delete(clock.GetUtcNow()));

        if (deleted.IsFailure)
        {
            return deleted;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
