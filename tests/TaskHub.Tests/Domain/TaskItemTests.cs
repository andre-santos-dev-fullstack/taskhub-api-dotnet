using TaskHub.Domain.Exceptions;
using TaskHub.Domain.Tasks;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Domain;

public class TaskItemTests
{
    [Fact]
    public void Create_StartsAsTodoLinkedToProject()
    {
        var project = NewProject();

        var task = TaskItem.Create(project, " Escrever README ", null, TaskPriority.High, Now.AddDays(1), Now);

        Assert.Equal(project.Id, task.ProjectId);
        Assert.Equal("Escrever README", task.Title);
        Assert.Equal(TaskItemStatus.Todo, task.Status);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.False(task.IsClosed);
    }

    [Fact]
    public void Create_InArchivedProject_ThrowsBusinessRule()
    {
        var project = NewProject();
        project.Archive(Now);

        Assert.Throws<BusinessRuleException>(() => NewTask(project));
    }

    [Fact]
    public void Create_InDeletedProject_ThrowsEntityDeleted()
    {
        var project = NewProject();
        project.Delete(Now);

        Assert.Throws<EntityDeletedException>(() => NewTask(project));
    }

    [Fact]
    public void Create_WithDueDateInThePast_Throws()
    {
        Assert.Throws<DomainValidationException>(() => NewTask(dueDate: Now.AddMinutes(-1)));
    }

    [Fact]
    public void Create_WithUndefinedPriority_Throws()
    {
        Assert.Throws<DomainValidationException>(() => NewTask(priority: (TaskPriority)99));
    }

    [Fact]
    public void Create_NormalizesDueDateToUtc()
    {
        var localDueDate = new DateTimeOffset(2026, 1, 20, 9, 0, 0, TimeSpan.FromHours(-3));

        var task = NewTask(dueDate: localDueDate);

        Assert.Equal(TimeSpan.Zero, task.DueDate!.Value.Offset);
        Assert.Equal(localDueDate, task.DueDate);
    }

    [Fact]
    public void ChangeStatus_AlongAllowedPath_UpdatesStatusAndUpdatedAt()
    {
        var task = NewTask();
        var later = Now.AddHours(2);

        task.ChangeStatus(TaskItemStatus.InProgress, later);

        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(later, task.UpdatedAt);
    }

    [Fact]
    public void ChangeStatus_NotAllowed_Throws()
    {
        var task = NewTask();

        var exception = Assert.Throws<InvalidStatusTransitionException>(
            () => task.ChangeStatus(TaskItemStatus.Done, Now));

        Assert.Equal(nameof(TaskItemStatus.Todo), exception.From);
        Assert.Equal(nameof(TaskItemStatus.Done), exception.To);
        Assert.Equal(TaskItemStatus.Todo, task.Status);
    }

    [Fact]
    public void ChangeStatus_ToCurrentStatus_IsNoOp()
    {
        var task = NewTask();

        task.ChangeStatus(TaskItemStatus.Todo, Now.AddHours(1));

        Assert.Equal(Now, task.UpdatedAt);
    }

    [Fact]
    public void ChangeStatus_DoneTaskCanBeReopened()
    {
        var task = TaskWithStatus(TaskItemStatus.Done);

        task.ChangeStatus(TaskItemStatus.InProgress, Now);

        Assert.Equal(TaskItemStatus.InProgress, task.Status);
    }

    [Theory]
    [InlineData(TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void ClosedTask_RejectsEdits(TaskItemStatus closedStatus)
    {
        var task = TaskWithStatus(closedStatus);

        Assert.True(task.IsClosed);
        Assert.Throws<BusinessRuleException>(() => task.UpdateDetails("Outro", null, null, Now));
        Assert.Throws<BusinessRuleException>(() => task.ChangePriority(TaskPriority.High, Now));
    }

    [Fact]
    public void UpdateDetails_KeepingAnOverdueDueDate_IsAllowed()
    {
        var dueDate = Now.AddDays(1);
        var task = NewTask(dueDate: dueDate);
        var afterDueDate = Now.AddDays(3);

        task.UpdateDetails("Título corrigido", null, dueDate, afterDueDate);

        Assert.Equal("Título corrigido", task.Title);
        Assert.Equal(dueDate, task.DueDate);
    }

    [Fact]
    public void UpdateDetails_WithNewDueDateInThePast_Throws()
    {
        var task = NewTask(dueDate: Now.AddDays(1));

        Assert.Throws<DomainValidationException>(
            () => task.UpdateDetails("Título", null, Now.AddDays(-1), Now));
    }

    [Fact]
    public void ChangePriority_UpdatesPriority()
    {
        var task = NewTask(priority: TaskPriority.Low);

        task.ChangePriority(TaskPriority.High, Now);

        Assert.Equal(TaskPriority.High, task.Priority);
    }

    [Fact]
    public void DeletedTask_RejectsEveryOperation()
    {
        var task = NewTask();
        task.Delete(Now);

        Assert.Throws<EntityDeletedException>(() => task.ChangeStatus(TaskItemStatus.InProgress, Now));
        Assert.Throws<EntityDeletedException>(() => task.ChangePriority(TaskPriority.High, Now));
        Assert.Throws<EntityDeletedException>(() => task.UpdateDetails("x", null, null, Now));
        Assert.Throws<EntityDeletedException>(() => task.Delete(Now));
    }
}
