using Microsoft.AspNetCore.Mvc;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Tasks;
using TaskHub.Application.Tasks.ChangePriority;
using TaskHub.Application.Tasks.ChangeStatus;
using TaskHub.Application.Tasks.Create;
using TaskHub.Application.Tasks.Delete;
using TaskHub.Application.Tasks.GetById;
using TaskHub.Application.Tasks.List;
using TaskHub.Application.Tasks.Update;

namespace TaskHub.Api.Controllers;

/// <summary>Tarefas de um projeto.</summary>
/// <remarks>
/// Recurso aninhado em <c>/projects/{projectId}/tasks</c>: a tarefa só existe dentro do projeto, e
/// é pelo projeto que a permissão é verificada.
/// </remarks>
[Route($"{V1}/projects/{{projectId:guid}}/tasks")]
public sealed class TasksController : ApiControllerBase
{
    /// <summary>Lista tarefas do projeto com paginação, filtros e ordenação.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<TaskResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<TaskResponse>>> List(
        Guid projectId,
        [FromQuery] ListTasksQuery query,
        [FromServices] ListTasksHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(projectId, query, cancellationToken));

    [HttpGet("{taskId:guid}")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> GetById(
        Guid projectId,
        Guid taskId,
        [FromServices] GetTaskByIdHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(projectId, taskId, cancellationToken));

    /// <summary>Cria uma tarefa; projeto arquivado devolve 409.</summary>
    [HttpPost]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponse>> Create(
        Guid projectId,
        CreateTaskRequest request,
        [FromServices] CreateTaskHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(projectId, request, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { projectId, taskId = result.Value.Id }, result.Value)
            : Problem(result.Error);
    }

    /// <summary>Substitui título, descrição e prazo.</summary>
    [HttpPut("{taskId:guid}")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponse>> Update(
        Guid projectId,
        Guid taskId,
        UpdateTaskRequest request,
        [FromServices] UpdateTaskHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(projectId, taskId, request, cancellationToken));

    /// <summary>Altera o status; transição não permitida devolve 409.</summary>
    [HttpPatch("{taskId:guid}/status")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponse>> ChangeStatus(
        Guid projectId,
        Guid taskId,
        ChangeTaskStatusRequest request,
        [FromServices] ChangeTaskStatusHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(projectId, taskId, request, cancellationToken));

    /// <summary>Altera a prioridade; a resposta traz a urgência recalculada.</summary>
    [HttpPatch("{taskId:guid}/priority")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponse>> ChangePriority(
        Guid projectId,
        Guid taskId,
        ChangeTaskPriorityRequest request,
        [FromServices] ChangeTaskPriorityHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(projectId, taskId, request, cancellationToken));

    [HttpDelete("{taskId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(
        Guid projectId,
        Guid taskId,
        [FromServices] DeleteTaskHandler handler,
        CancellationToken cancellationToken) =>
        NoContentOrProblem(await handler.HandleAsync(projectId, taskId, cancellationToken));
}
