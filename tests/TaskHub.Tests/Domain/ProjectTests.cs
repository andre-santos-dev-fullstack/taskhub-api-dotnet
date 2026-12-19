using TaskHub.Domain.Exceptions;
using TaskHub.Domain.Projects;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Domain;

public class ProjectTests
{
    [Fact]
    public void Create_StartsActiveWithTrimmedNameAndOwner()
    {
        var ownerId = Guid.NewGuid();

        var project = Project.Create("  TaskHub  ", "   ", ownerId, Now);

        Assert.Equal("TaskHub", project.Name);
        Assert.Null(project.Description);
        Assert.Equal(ownerId, project.OwnerId);
        Assert.Equal(ProjectStatus.Active, project.Status);
    }

    [Fact]
    public void Create_GeneratesTimeOrderedUuidV7()
    {
        var project = NewProject();

        Assert.Equal(7, project.Id.Version);
    }

    [Fact]
    public void Create_WithLocalTime_ThrowsArgumentException()
    {
        var local = new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.FromHours(-3));

        Assert.Throws<ArgumentException>(() => Project.Create("TaskHub", null, Guid.NewGuid(), local));
    }

    [Fact]
    public void Create_WithoutOwner_Throws()
    {
        Assert.Throws<DomainValidationException>(() => Project.Create("TaskHub", null, Guid.Empty, Now));
    }

    [Fact]
    public void IsOwnedBy_ComparesOwner()
    {
        var ownerId = Guid.NewGuid();
        var project = Project.Create("TaskHub", null, ownerId, Now);

        Assert.True(project.IsOwnedBy(ownerId));
        Assert.False(project.IsOwnedBy(Guid.NewGuid()));
    }

    [Fact]
    public void Update_ChangesNameDescriptionAndUpdatedAt()
    {
        var project = NewProject();
        var later = Now.AddMinutes(5);

        project.Update("Novo nome", "Nova descrição", later);

        Assert.Equal("Novo nome", project.Name);
        Assert.Equal("Nova descrição", project.Description);
        Assert.Equal(later, project.UpdatedAt);
    }

    [Fact]
    public void ArchiveAndReactivate_ToggleStatus()
    {
        var project = NewProject();

        project.Archive(Now);
        Assert.Equal(ProjectStatus.Archived, project.Status);

        project.Reactivate(Now);
        Assert.Equal(ProjectStatus.Active, project.Status);
    }

    [Fact]
    public void Archive_WhenAlreadyArchived_DoesNotTouchUpdatedAt()
    {
        var project = NewProject();
        project.Archive(Now);

        project.Archive(Now.AddHours(1));

        Assert.Equal(Now, project.UpdatedAt);
    }

    [Fact]
    public void Delete_SetsDeletedAtAndBlocksFurtherChanges()
    {
        var project = NewProject();
        var later = Now.AddHours(1);

        project.Delete(later);

        Assert.True(project.IsDeleted);
        Assert.Equal(later, project.DeletedAt);
        Assert.Throws<EntityDeletedException>(() => project.Update("x", null, later));
        Assert.Throws<EntityDeletedException>(() => project.Archive(later));
        Assert.Throws<EntityDeletedException>(() => project.Delete(later));
    }
}
