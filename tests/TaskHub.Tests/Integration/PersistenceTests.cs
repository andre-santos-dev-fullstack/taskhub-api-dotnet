using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Domain.Projects;
using TaskHub.Domain.Users;
using TaskHub.Infrastructure.Persistence;
using static TaskHub.Tests.Integration.ApiTestClient;

namespace TaskHub.Tests.Integration;

/// <summary>Comportamentos que só um PostgreSQL real comprova.</summary>
[Collection(IntegrationTestGroup.Name)]
[Trait("Category", "Integration")]
public class PersistenceTests(TaskHubApiFactory factory)
{
    [Fact]
    public async Task ConcurrentUpdates_SecondWriterGetsConflict()
    {
        var projectId = await SeedProjectAsync();

        // Duas "requisições" leem a mesma versão (xmin) do projeto.
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        var firstCopy = await Db(first).Projects.SingleAsync(p => p.Id == projectId);
        var secondCopy = await Db(second).Projects.SingleAsync(p => p.Id == projectId);

        firstCopy.Update("Primeira edição", null, DateTimeOffset.UtcNow);
        await UnitOfWork(first).SaveChangesAsync(default);

        // A segunda grava sobre uma versão que já não existe: sem o xmin, sobrescreveria em silêncio.
        secondCopy.Update("Segunda edição", null, DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<PersistenceConflictException>(() => UnitOfWork(second).SaveChangesAsync(default));

        using var check = factory.Services.CreateScope();
        Assert.Equal("Primeira edição", (await Db(check).Projects.SingleAsync(p => p.Id == projectId)).Name);
    }

    [Fact]
    public async Task DuplicateEmail_PassingTheEarlyCheck_IsStoppedByTheUniqueIndex()
    {
        var email = UniqueEmail();

        // Simula dois cadastros simultâneos: ambos passaram pela checagem prévia do caso de uso.
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        Db(first).Users.Add(User.Create("Ana", email, "hash", UserRole.User, DateTimeOffset.UtcNow));
        Db(second).Users.Add(User.Create("Ana", email, "hash", UserRole.User, DateTimeOffset.UtcNow));

        await UnitOfWork(first).SaveChangesAsync(default);
        var conflict = await Assert.ThrowsAsync<PersistenceConflictException>(() => UnitOfWork(second).SaveChangesAsync(default));

        Assert.DoesNotContain("ux_users_email", conflict.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SoftDeletedRows_AreHiddenButStillStored()
    {
        var projectId = await SeedProjectAsync();

        using (var scope = factory.Services.CreateScope())
        {
            (await Db(scope).Projects.SingleAsync(p => p.Id == projectId)).Delete(DateTimeOffset.UtcNow);
            await UnitOfWork(scope).SaveChangesAsync(default);
        }

        using var check = factory.Services.CreateScope();
        Assert.False(await Db(check).Projects.AnyAsync(p => p.Id == projectId));
        Assert.True(await Db(check).Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == projectId && p.DeletedAt != null));
    }

    private async Task<Guid> SeedProjectAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = Db(scope);

        var owner = User.Create("Dono", UniqueEmail("owner"), "hash", UserRole.User, DateTimeOffset.UtcNow);
        var project = Project.Create("Original", null, owner.Id, DateTimeOffset.UtcNow);
        db.Users.Add(owner);
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        return project.Id;
    }

    private static TaskHubDbContext Db(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<TaskHubDbContext>();

    private static IUnitOfWork UnitOfWork(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
}
