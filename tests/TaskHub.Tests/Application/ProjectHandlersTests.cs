using NSubstitute;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Projects;
using TaskHub.Application.Projects.Create;
using TaskHub.Application.Projects.Delete;
using TaskHub.Application.Projects.GetById;
using TaskHub.Application.Projects.List;
using TaskHub.Application.Projects.Update;
using TaskHub.Domain.Projects;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Application;

public class ProjectHandlersTests
{
    private readonly IProjectRepository _projects = Substitute.For<IProjectRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FixedTimeProvider _clock = new(Now.AddHours(1));
    private readonly Guid _ownerId = Guid.NewGuid();

    [Fact]
    public async Task Create_UsesTheAuthenticatedUserAsOwner()
    {
        var handler = new CreateProjectHandler(
            _projects, new FakeCurrentUser(_ownerId), _unitOfWork, new CreateProjectRequestValidator(), _clock);

        var result = await handler.HandleAsync(new CreateProjectRequest("TaskHub", null), default);

        Assert.Equal(_ownerId, result.Value.OwnerId);
        Assert.Equal(ProjectStatus.Active, result.Value.Status);
        _projects.Received(1).Add(Arg.Any<Project>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetById_ForOwner_ReturnsProject()
    {
        var project = StoredProject();

        var result = await GetById(new FakeCurrentUser(_ownerId)).HandleAsync(project.Id, default);

        Assert.Equal(project.Id, result.Value.Id);
    }

    [Fact]
    public async Task GetById_ForAnotherUser_ReturnsForbidden()
    {
        var project = StoredProject();

        var result = await GetById(new FakeCurrentUser(Guid.NewGuid())).HandleAsync(project.Id, default);

        Assert.Equal(ErrorType.Forbidden, result.Error?.Type);
    }

    [Fact]
    public async Task GetById_ForAdmin_ReturnsAnyProject()
    {
        var project = StoredProject();

        var result = await GetById(new FakeCurrentUser(Guid.NewGuid(), isAdmin: true)).HandleAsync(project.Id, default);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task GetById_WhenMissing_ReturnsNotFound()
    {
        var result = await GetById(new FakeCurrentUser(_ownerId)).HandleAsync(Guid.NewGuid(), default);

        Assert.Equal(ErrorType.NotFound, result.Error?.Type);
        Assert.Equal("project.not_found", result.Error?.Code);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task List_FiltersByOwnerUnlessAdmin(bool isAdmin)
    {
        var userId = Guid.NewGuid();
        var query = new ListProjectsQuery();
        _projects.ListAsync(query, Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Project>([], 1, 20, 0));
        var handler = new ListProjectsHandler(_projects, new FakeCurrentUser(userId, isAdmin), new ListProjectsQueryValidator());

        await handler.HandleAsync(query, default);

        Guid? expectedOwner = isAdmin ? null : userId;
        await _projects.Received(1).ListAsync(query, expectedOwner, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_ToArchived_ArchivesAndSaves()
    {
        var project = StoredProject();
        var handler = new UpdateProjectHandler(Access(new FakeCurrentUser(_ownerId)), _unitOfWork, new UpdateProjectRequestValidator(), _clock);

        var result = await handler.HandleAsync(project.Id, new UpdateProjectRequest("Novo", null, ProjectStatus.Archived), default);

        Assert.Equal(ProjectStatus.Archived, result.Value.Status);
        Assert.Equal("Novo", result.Value.Name);
        Assert.Equal(_clock.GetUtcNow(), result.Value.UpdatedAt);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_ByAnotherUser_IsForbiddenAndNothingIsSaved()
    {
        var project = StoredProject();
        var handler = new DeleteProjectHandler(Access(new FakeCurrentUser(Guid.NewGuid())), _unitOfWork, _clock);

        var result = await handler.HandleAsync(project.Id, default);

        Assert.Equal(ErrorType.Forbidden, result.Error?.Type);
        Assert.False(project.IsDeleted);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_ByOwner_SoftDeletes()
    {
        var project = StoredProject();
        var handler = new DeleteProjectHandler(Access(new FakeCurrentUser(_ownerId)), _unitOfWork, _clock);

        var result = await handler.HandleAsync(project.Id, default);

        Assert.True(result.IsSuccess);
        Assert.True(project.IsDeleted);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Project StoredProject()
    {
        var project = Project.Create("TaskHub", null, _ownerId, Now);
        _projects.GetByIdAsync(project.Id, Arg.Any<CancellationToken>()).Returns(project);
        return project;
    }

    private ProjectAccessService Access(FakeCurrentUser user) => new(_projects, user);

    private GetProjectByIdHandler GetById(FakeCurrentUser user) => new(Access(user));
}
