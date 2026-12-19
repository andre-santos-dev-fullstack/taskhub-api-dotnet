using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using TaskHub.Application;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Domain.Tasks;
using TaskHub.Domain.Tasks.Prioritization;

namespace TaskHub.Tests.Application;

public class DependencyInjectionTests
{
    public static TheoryData<Type> HandlerTypes() =>
        new(typeof(DependencyInjection).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsPublic: true } && type.Name.EndsWith("Handler", StringComparison.Ordinal)));

    [Theory]
    [MemberData(nameof(HandlerTypes))]
    public void EveryHandler_IsRegisteredAndResolvable(Type handlerType)
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService(handlerType));
    }

    [Fact]
    public void PriorityStrategies_AreDiscoveredForEveryPriority()
    {
        using var provider = BuildProvider();

        var factory = provider.GetRequiredService<PriorityStrategyFactory>();

        foreach (var priority in Enum.GetValues<TaskPriority>())
        {
            Assert.Equal(priority, factory.GetStrategy(priority).Priority);
        }
    }

    /// <summary>
    /// Container com os registros reais da Application e substitutos para as portas que a
    /// Infrastructure e a Api implementam. ValidateOnBuild detecta dependência faltando já aqui.
    /// </summary>
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddApplication();

        services.AddScoped(_ => Substitute.For<IUserRepository>());
        services.AddScoped(_ => Substitute.For<IProjectRepository>());
        services.AddScoped(_ => Substitute.For<ITaskRepository>());
        services.AddScoped(_ => Substitute.For<IUnitOfWork>());
        services.AddScoped(_ => Substitute.For<IPasswordHasher>());
        services.AddScoped(_ => Substitute.For<IAccessTokenProvider>());
        services.AddScoped(_ => Substitute.For<ICurrentUser>());

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
