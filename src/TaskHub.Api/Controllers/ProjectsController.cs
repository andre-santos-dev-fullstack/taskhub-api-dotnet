using Microsoft.AspNetCore.Mvc;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Projects;
using TaskHub.Application.Projects.Create;
using TaskHub.Application.Projects.Delete;
using TaskHub.Application.Projects.GetById;
using TaskHub.Application.Projects.List;
using TaskHub.Application.Projects.Update;

namespace TaskHub.Api.Controllers;

/// <summary>Projetos do usuário autenticado (ou de todos, para Admin).</summary>
[Route($"{V1}/projects")]
public sealed class ProjectsController : ApiControllerBase
{
    /// <summary>Lista projetos com paginação, filtros e ordenação.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ProjectResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ProjectResponse>>> List(
        [FromQuery] ListProjectsQuery query,
        [FromServices] ListProjectsHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(query, cancellationToken));

    /// <response code="403">O projeto pertence a outro usuário.</response>
    /// <response code="404">Projeto inexistente ou excluído.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> GetById(
        Guid id,
        [FromServices] GetProjectByIdHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(id, cancellationToken));

    /// <summary>Cria um projeto; o dono é o usuário do token.</summary>
    [HttpPost]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProjectResponse>> Create(
        CreateProjectRequest request,
        [FromServices] CreateProjectHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : Problem(result.Error);
    }

    /// <summary>Substitui nome, descrição e status (Active ou Archived).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectResponse>> Update(
        Guid id,
        UpdateProjectRequest request,
        [FromServices] UpdateProjectHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(id, request, cancellationToken));

    /// <summary>Exclui logicamente o projeto; suas tarefas deixam de ser acessíveis.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(
        Guid id,
        [FromServices] DeleteProjectHandler handler,
        CancellationToken cancellationToken) =>
        NoContentOrProblem(await handler.HandleAsync(id, cancellationToken));
}
