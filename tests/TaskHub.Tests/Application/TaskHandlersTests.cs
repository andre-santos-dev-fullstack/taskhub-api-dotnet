using NSubstitute;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Projects;
using TaskHub.Application.Tasks;
using TaskHub.Application.Tasks.ChangeStatus;
using TaskHub.Application.Tasks.Create;
using TaskHub.Application.Tasks.Delete;
using TaskHub.Application.Tasks.GetById;
using TaskHub.Application.Tasks.List;
using TaskHub.Domain.Projects;
using TaskHub.Domain.Tasks;
using TaskHub.Domain.Tasks.Prioritization;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Application;

public class TaskHandlersTests
{
    private readonly IProjectRepository _projects = Substitute.For<IProjectRepository>();
    private readonly ITaskRepository _tasks = Substitute.For<ITaskRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FixedTimeProvider _clock = new(Now);
    private readonly Guid _ownerId = Guid.NewGuid();
    private readonly TaskResponseMapper _mapper;

    public TaskHandlersTests()
    {
        _mapper = new TaskResponseMapper(new TaskUrgencyCalculator(new PriorityStrategyFactory(AllStrategies())), _clock);
    }

    [Fact]
    public async Task Create_InOwnedProject_PersistsAndReturnsUrgency()
    {
        var project = StoredProject();

        var result = await Create().HandleAsync(
            project.Id,
            new CreateTaskRequest("Escrever README", null, TaskPriority.High, Now.AddHours(10)),
            default);

        Assert.Equal(project.Id, result.Value.ProjectId);
        Assert.Equal(TaskItemStatus.Todo, result.Value.Status);
        Assert.Equal(80, result.Value.UrgencyScore);
        _tasks.Received(1).Add(Arg.Any<TaskItem>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_InMissingProject_ReturnsNotFound()
    {
        var result = await Create().HandleAsync(Guid.NewGuid(), new CreateTaskRequest("Tarefa", null), default);

        Assert.Equal(ErrorType.NotFound, result.Error?.Type);
        _tasks.DidNotReceive().Add(Arg.Any<TaskItem>());
    }

    [Fact]
    public async Task Create_InArchivedProject_ReturnsConflict()
    {
        var project = StoredProject();
        project.Archive(Now);

        var result = await Create().HandleAsync(project.Id, new CreateTaskRequest("Tarefa", null), default);

        Assert.Equal(ErrorType.Conflict, result.Error?.Type);
        Assert.Equal("business_rule.violation", result.Error?.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WithPastDueDate_ReturnsValidationFromDomain()
    {
        var project = StoredProject();

        var result = await Create().HandleAsync(
            project.Id,
            new CreateTaskRequest("Tarefa", null, DueDate: Now.AddDays(-1)),
            default);

        Assert.Equal(ErrorType.Validation, result.Error?.Type);
        Assert.Equal("domain.validation", result.Error?.Code);
    }

    [Fact]
    public async Task Create_InAnotherUsersProject_ReturnsForbidden()
    {
        var project = StoredProject();

        var handler = new CreateTaskHandler(
            new ProjectAccessService(_projects, new FakeCurrentUser(Guid.NewGuid())),
            _tasks, _unitOfWork, new CreateTaskRequestValidator(), _mapper, _clock);

        var result = await handler.HandleAsync(project.Id, new CreateTaskRequest("Tarefa", null), default);

        Assert.Equal(ErrorType.Forbidden, result.Error?.Type);
    }

    [Fact]
    public async Task ChangeStatus_AlongAllowedTransition_Saves()
    {
        var (project, task) = StoredTask();

        var result = await ChangeStatus().HandleAsync(
            project.Id, task.Id, new ChangeTaskStatusRequest(TaskItemStatus.InProgress), default);

        Assert.Equal(TaskItemStatus.InProgress, result.Value.Status);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_InvalidTransition_ReturnsConflictWithoutSaving()
    {
        var (project, task) = StoredTask();

        var result = await ChangeStatus().HandleAsync(
            project.Id, task.Id, new ChangeTaskStatusRequest(TaskItemStatus.Done), default);

        Assert.Equal(ErrorType.Conflict, result.Error?.Type);
        Assert.Equal("task.invalid_status_transition", result.Error?.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetById_TaskNotInProject_ReturnsNotFound()
    {
        var project = StoredProject();

        var result = await new GetTaskByIdHandler(TaskAccess(), _mapper).HandleAsync(project.Id, Guid.NewGuid(), default);

        Assert.Equal(ErrorType.NotFound, result.Error?.Type);
        Assert.Equal("task.not_found", result.Error?.Code);
    }

    [Fact]
    public async Task List_InAccessibleProject_MapsPage()
    {
        var (project, task) = StoredTask();
        var query = new ListTasksQuery();
        _tasks.ListAsync(project.Id, query, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<TaskItem>([task], 1, 20, 1));

        var result = await new ListTasksHandler(ProjectAccess(), _tasks, new ListTasksQueryValidator(), _mapper)
            .HandleAsync(project.Id, query, default);

        Assert.Equal(1, result.Value.TotalCount);
        Assert.Equal(task.Id, Assert.Single(result.Value.Items).Id);
    }

    [Fact]
    public async Task Delete_SoftDeletesAndSaves()
    {
        var (project, task) = StoredTask();

        var result = await new DeleteTaskHandler(TaskAccess(), _unitOfWork, _clock).HandleAsync(project.Id, task.Id, default);

        Assert.True(result.IsSuccess);
        Assert.True(task.IsDeleted);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Project StoredProject()
    {
        var project = Project.Create("TaskHub", null, _ownerId, Now);
        _projects.GetByIdAsync(project.Id, Arg.Any<CancellationToken>()).Returns(project);
        return project;
    }

    private (Project Project, TaskItem Task) StoredTask()
    {
        var project = StoredProject();
        var task = NewTask(project);
        _tasks.GetByIdAsync(project.Id, task.Id, Arg.Any<CancellationToken>()).Returns(task);
        return (project, task);
    }

    private ProjectAccessService ProjectAccess() => new(_projects, new FakeCurrentUser(_ownerId));

    private TaskAccessService TaskAccess() => new(ProjectAccess(), _tasks);

    private CreateTaskHandler Create() =>
        new(ProjectAccess(), _tasks, _unitOfWork, new CreateTaskRequestValidator(), _mapper, _clock);

    private ChangeTaskStatusHandler ChangeStatus() =>
        new(TaskAccess(), _unitOfWork, new ChangeTaskStatusRequestValidator(), _mapper, _clock);
}
