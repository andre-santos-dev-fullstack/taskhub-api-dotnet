using System.Net;
using System.Net.Http.Json;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Projects.Update;
using TaskHub.Application.Tasks;
using TaskHub.Application.Tasks.ChangePriority;
using TaskHub.Application.Tasks.ChangeStatus;
using TaskHub.Application.Tasks.Create;
using TaskHub.Application.Tasks.Update;
using TaskHub.Domain.Projects;
using TaskHub.Domain.Tasks;
using static TaskHub.Tests.Integration.ApiTestClient;
using static TaskHub.Tests.Integration.ProjectEndpointsTests;

namespace TaskHub.Tests.Integration;

[Collection(IntegrationTestGroup.Name)]
[Trait("Category", "Integration")]
public class TaskEndpointsTests(TaskHubApiFactory factory)
{
    [Fact]
    public async Task Crud_FullLifecycle()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client, "Projeto");
        var tasksUrl = $"/api/v1/projects/{project.Id}/tasks";

        var created = await client.PostAsJsonAsync(tasksUrl, new CreateTaskRequest("Escrever README", "Detalhes", TaskPriority.High, DateTimeOffset.UtcNow.AddHours(10)), Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var task = await created.ReadAsync<TaskResponse>();
        Assert.Equal(TaskItemStatus.Todo, task.Status);
        Assert.Equal(80, task.UrgencyScore);

        var updated = await (await client.PutAsJsonAsync($"{tasksUrl}/{task.Id}", new UpdateTaskRequest("README final", null, null), Json))
            .ReadAsync<TaskResponse>();
        Assert.Equal("README final", updated.Title);
        Assert.Null(updated.DueDate);

        var reprioritized = await (await client.PatchAsJsonAsync($"{tasksUrl}/{task.Id}/priority", new ChangeTaskPriorityRequest(TaskPriority.Low), Json))
            .ReadAsync<TaskResponse>();
        Assert.Equal(TaskPriority.Low, reprioritized.Priority);
        Assert.Equal(10, reprioritized.UrgencyScore);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{tasksUrl}/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{tasksUrl}/{task.Id}")).StatusCode);
    }

    [Fact]
    public async Task Status_FollowsTheStateMachine()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var (tasksUrl, task) = await CreateTaskAsync(client);
        var statusUrl = $"{tasksUrl}/{task.Id}/status";

        var skipped = await client.PatchAsJsonAsync(statusUrl, new ChangeTaskStatusRequest(TaskItemStatus.Done), Json);
        Assert.Equal(HttpStatusCode.Conflict, skipped.StatusCode);
        Assert.Equal("task.invalid_status_transition", (await skipped.ReadProblemAsync()).Code);

        foreach (var status in new[] { TaskItemStatus.InProgress, TaskItemStatus.Done, TaskItemStatus.InProgress })
        {
            var response = await client.PatchAsJsonAsync(statusUrl, new ChangeTaskStatusRequest(status), Json);
            Assert.Equal(status, (await response.ReadAsync<TaskResponse>()).Status);
        }
    }

    [Fact]
    public async Task ClosedTask_RejectsEdits()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var (tasksUrl, task) = await CreateTaskAsync(client);
        await client.PatchAsJsonAsync($"{tasksUrl}/{task.Id}/status", new ChangeTaskStatusRequest(TaskItemStatus.Cancelled), Json);

        var response = await client.PutAsJsonAsync($"{tasksUrl}/{task.Id}", new UpdateTaskRequest("Outro", null, null), Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_InArchivedProject_Returns409()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client, "Encerrado");
        await client.PutAsJsonAsync($"/api/v1/projects/{project.Id}", new UpdateProjectRequest("Encerrado", null, ProjectStatus.Archived), Json);

        var response = await client.PostAsJsonAsync($"/api/v1/projects/{project.Id}/tasks", new CreateTaskRequest("Nova", null), Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("business_rule.violation", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Create_InMissingProject_Returns404()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync($"/api/v1/projects/{Guid.NewGuid()}/tasks", new CreateTaskRequest("Órfã", null), Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithPastDueDate_Returns400()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client, "Projeto");

        var response = await client.PostAsJsonAsync(
            $"/api/v1/projects/{project.Id}/tasks",
            new CreateTaskRequest("Atrasada", null, DueDate: DateTimeOffset.UtcNow.AddDays(-1)),
            Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("domain.validation", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task AnotherUser_CannotReachTasksEvenKnowingTheIds()
    {
        var (owner, _) = await factory.CreateAuthenticatedClientAsync();
        var (intruder, _) = await factory.CreateAuthenticatedClientAsync();
        var (tasksUrl, task) = await CreateTaskAsync(owner);

        Assert.Equal(HttpStatusCode.Forbidden, (await intruder.GetAsync($"{tasksUrl}/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await intruder.GetAsync(tasksUrl)).StatusCode);

        // Projeto próprio na rota com a tarefa alheia: a tarefa não pertence a esse projeto.
        var ownProject = await CreateProjectAsync(intruder, "Meu");
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.GetAsync($"/api/v1/projects/{ownProject.Id}/tasks/{task.Id}")).StatusCode);
    }

    [Fact]
    public async Task List_SortsPriorityByMeaningNotAlphabetically()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client, "Projeto");
        var tasksUrl = $"/api/v1/projects/{project.Id}/tasks";

        foreach (var priority in new[] { TaskPriority.Medium, TaskPriority.High, TaskPriority.Low })
        {
            await client.PostAsJsonAsync(tasksUrl, new CreateTaskRequest($"Tarefa {priority}", null, priority), Json);
        }

        var page = await (await client.GetAsync($"{tasksUrl}?sortBy=Priority&sortDirection=Desc")).ReadAsync<PagedResult<TaskResponse>>();

        // Gravadas como texto, a ordem alfabética seria Medium, Low, High.
        Assert.Equal([TaskPriority.High, TaskPriority.Medium, TaskPriority.Low], page.Items.Select(t => t.Priority));
    }

    [Fact]
    public async Task List_FiltersByStatusPriorityAndSearch()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client, "Projeto");
        var tasksUrl = $"/api/v1/projects/{project.Id}/tasks";
        var target = await (await client.PostAsJsonAsync(tasksUrl, new CreateTaskRequest("Configurar Docker", null, TaskPriority.High), Json)).ReadAsync<TaskResponse>();
        await client.PostAsJsonAsync(tasksUrl, new CreateTaskRequest("Configurar CI", null, TaskPriority.Low), Json);
        await client.PostAsJsonAsync(tasksUrl, new CreateTaskRequest("Docker Compose", null, TaskPriority.High), Json);
        await client.PatchAsJsonAsync($"{tasksUrl}/{target.Id}/status", new ChangeTaskStatusRequest(TaskItemStatus.InProgress), Json);

        var page = await (await client.GetAsync($"{tasksUrl}?status=InProgress&priority=High&search=configurar"))
            .ReadAsync<PagedResult<TaskResponse>>();

        Assert.Equal(target.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task DeletingTheProject_HidesItsTasks()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var (tasksUrl, task) = await CreateTaskAsync(client);

        await client.DeleteAsync(tasksUrl.Replace("/tasks", string.Empty, StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{tasksUrl}/{task.Id}")).StatusCode);
    }

    private static async Task<(string TasksUrl, TaskResponse Task)> CreateTaskAsync(HttpClient client)
    {
        var project = await CreateProjectAsync(client, "Projeto");
        var tasksUrl = $"/api/v1/projects/{project.Id}/tasks";

        var response = await client.PostAsJsonAsync(tasksUrl, new CreateTaskRequest("Tarefa", null), Json);
        response.EnsureSuccessStatusCode();

        return (tasksUrl, await response.ReadAsync<TaskResponse>());
    }
}
