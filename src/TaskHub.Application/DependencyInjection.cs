using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskHub.Application.Projects;
using TaskHub.Application.Projects.Create;
using TaskHub.Application.Projects.Delete;
using TaskHub.Application.Projects.GetById;
using TaskHub.Application.Projects.List;
using TaskHub.Application.Projects.Update;
using TaskHub.Application.Tasks;
using TaskHub.Application.Tasks.ChangePriority;
using TaskHub.Application.Tasks.ChangeStatus;
using TaskHub.Application.Tasks.Create;
using TaskHub.Application.Tasks.Delete;
using TaskHub.Application.Tasks.GetById;
using TaskHub.Application.Tasks.List;
using TaskHub.Application.Tasks.Update;
using TaskHub.Application.Users.GetCurrentUser;
using TaskHub.Application.Users.Login;
using TaskHub.Application.Users.Register;
using TaskHub.Application.Users.UpdateProfile;
using TaskHub.Domain.Tasks.Prioritization;

namespace TaskHub.Application;

/// <summary>
/// Registro das dependências da Application. Cada camada expõe o seu próprio método, e a Api
/// apenas os compõe; assim nenhuma camada precisa conhecer os detalhes internos de outra.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        AddPrioritization(services);

        services.AddScoped<ProjectAccessService>();
        services.AddScoped<TaskAccessService>();
        services.AddScoped<TaskResponseMapper>();

        // Handlers listados um a um, sem varredura por reflexão: a lista abaixo é o inventário
        // de casos de uso da aplicação. Um handler que não for registrado aqui faz o teste
        // DependencyInjectionTests falhar.
        services.AddScoped<RegisterUserHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<GetCurrentUserHandler>();
        services.AddScoped<UpdateProfileHandler>();

        services.AddScoped<CreateProjectHandler>();
        services.AddScoped<ListProjectsHandler>();
        services.AddScoped<GetProjectByIdHandler>();
        services.AddScoped<UpdateProjectHandler>();
        services.AddScoped<DeleteProjectHandler>();

        services.AddScoped<CreateTaskHandler>();
        services.AddScoped<ListTasksHandler>();
        services.AddScoped<GetTaskByIdHandler>();
        services.AddScoped<UpdateTaskHandler>();
        services.AddScoped<ChangeTaskStatusHandler>();
        services.AddScoped<ChangeTaskPriorityHandler>();
        services.AddScoped<DeleteTaskHandler>();

        return services;
    }

    /// <summary>
    /// Registra todas as implementações de <see cref="IPriorityStrategy"/> do Domain.
    /// </summary>
    /// <remarks>
    /// Aqui a varredura é intencional, ao contrário dos handlers: é ela que completa o Open/Closed
    /// das estratégias. Uma nova prioridade exige só o valor no enum e a classe da estratégia, e
    /// nenhuma linha muda aqui, na factory ou no calculador. Se a classe for esquecida, a factory
    /// falha na inicialização.
    /// </remarks>
    private static void AddPrioritization(IServiceCollection services)
    {
        var strategyTypes = typeof(IPriorityStrategy).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IPriorityStrategy)));

        foreach (var strategyType in strategyTypes)
        {
            services.AddSingleton(typeof(IPriorityStrategy), strategyType);
        }

        services.AddSingleton<PriorityStrategyFactory>();
        services.AddSingleton<TaskUrgencyCalculator>();
    }
}
