using System.Net;
using System.Net.Http.Json;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Projects;
using TaskHub.Application.Projects.Create;
using TaskHub.Application.Projects.Update;
using TaskHub.Domain.Projects;
using static TaskHub.Tests.Integration.ApiTestClient;

namespace TaskHub.Tests.Integration;

[Collection(IntegrationTestGroup.Name)]
[Trait("Category", "Integration")]
public class ProjectEndpointsTests(TaskHubApiFactory factory)
{
    [Fact]
    public async Task Crud_FullLifecycle()
    {
        var (client, user) = await factory.CreateAuthenticatedClientAsync();

        var created = await client.PostAsJsonAsync("/api/v1/projects", new CreateProjectRequest("Portfólio", "TaskHub"), Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var project = await created.ReadAsync<ProjectResponse>();
        Assert.Equal(user.Id, project.OwnerId);
        Assert.Equal($"/api/v1/projects/{project.Id}", created.Headers.Location?.AbsolutePath);

        var fetched = await (await client.GetAsync(created.Headers.Location)).ReadAsync<ProjectResponse>();
        Assert.Equal(project.Id, fetched.Id);

        var updated = await client.PutAsJsonAsync(
            $"/api/v1/projects/{project.Id}", new UpdateProjectRequest("Renomeado", null, ProjectStatus.Archived), Json);
        var updatedProject = await updated.ReadAsync<ProjectResponse>();
        Assert.Equal("Renomeado", updatedProject.Name);
        Assert.Equal(ProjectStatus.Archived, updatedProject.Status);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/projects/{project.Id}")).StatusCode);

        var afterDelete = await client.GetAsync($"/api/v1/projects/{project.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
        Assert.Equal("project.not_found", (await afterDelete.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task AnotherUser_CannotReadUpdateOrDelete()
    {
        var (owner, _) = await factory.CreateAuthenticatedClientAsync();
        var (intruder, _) = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(owner, "Privado");

        var read = await intruder.GetAsync($"/api/v1/projects/{project.Id}");
        var update = await intruder.PutAsJsonAsync($"/api/v1/projects/{project.Id}", new UpdateProjectRequest("Invadido", null, ProjectStatus.Active), Json);
        var delete = await intruder.DeleteAsync($"/api/v1/projects/{project.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal("project.forbidden", (await read.ReadProblemAsync()).Code);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);

        var stillThere = await (await owner.GetAsync($"/api/v1/projects/{project.Id}")).ReadAsync<ProjectResponse>();
        Assert.Equal("Privado", stillThere.Name);
    }

    [Fact]
    public async Task Admin_CanReadAnyProject()
    {
        var (owner, _) = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(owner, "De outro usuário");
        var admin = await factory.CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/v1/projects/{project.Id}")).StatusCode);
    }

    [Fact]
    public async Task List_ShowsOnlyOwnProjects_PagedAndSorted()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var (other, _) = await factory.CreateAuthenticatedClientAsync();
        await CreateProjectAsync(other, "Alheio");

        foreach (var name in new[] { "Charlie", "Alpha", "Bravo" })
        {
            await CreateProjectAsync(client, name);
        }

        var page = await (await client.GetAsync("/api/v1/projects?sortBy=Name&sortDirection=Asc&page=1&pageSize=2"))
            .ReadAsync<PagedResult<ProjectResponse>>();

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(["Alpha", "Bravo"], page.Items.Select(p => p.Name));
    }

    [Fact]
    public async Task List_FiltersByStatusAndSearch()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        await CreateProjectAsync(client, "Backend .NET");
        var archived = await CreateProjectAsync(client, "Backend antigo");
        await client.PutAsJsonAsync($"/api/v1/projects/{archived.Id}", new UpdateProjectRequest("Backend antigo", null, ProjectStatus.Archived), Json);
        await CreateProjectAsync(client, "Frontend");

        var page = await (await client.GetAsync("/api/v1/projects?status=Active&search=BACKEND"))
            .ReadAsync<PagedResult<ProjectResponse>>();

        Assert.Equal("Backend .NET", Assert.Single(page.Items).Name);
    }

    [Fact]
    public async Task Search_TreatsLikeWildcardsAsText()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        await CreateProjectAsync(client, "Meta 100%");
        await CreateProjectAsync(client, "Meta 1000");

        var page = await (await client.GetAsync("/api/v1/projects?search=100%25")).ReadAsync<PagedResult<ProjectResponse>>();

        Assert.Equal("Meta 100%", Assert.Single(page.Items).Name);
    }

    [Fact]
    public async Task List_WithPageSizeAboveLimit_Returns400()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/projects?pageSize=500")).StatusCode);
    }

    internal static async Task<ProjectResponse> CreateProjectAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/v1/projects", new CreateProjectRequest(name, null), Json);
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<ProjectResponse>();
    }
}
