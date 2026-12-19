using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Infrastructure.Persistence;
using TaskHub.Infrastructure.Persistence.Repositories;
using TaskHub.Infrastructure.Persistence.Seeding;
using TaskHub.Infrastructure.Security;

namespace TaskHub.Infrastructure;

/// <summary>
/// Registro das implementações concretas das abstrações da Application (Dependency Inversion: a
/// Application declara as interfaces, e esta camada as cumpre).
/// </summary>
public static class DependencyInjection
{
    public const string ConnectionStringName = "TaskHub";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        AddPersistence(services, configuration);
        AddSecurity(services, configuration);

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' não configurada (ConnectionStrings__{ConnectionStringName}).");

        services.AddDbContext<TaskHubDbContext>(options => options.UseTaskHubNpgsql(connectionString));

        // Mesma instância do DbContext do escopo: os repositórios e a Unit of Work enxergam e
        // gravam as mesmas entidades rastreadas.
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<TaskHubDbContext>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();

        services.AddOptions<AdminSeedOptions>().Bind(configuration.GetSection(AdminSeedOptions.SectionName));
        services.AddScoped<AdminUserSeeder>();
    }

    private static void AddSecurity(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        // Sem estado e thread-safe: uma instância para a aplicação inteira.
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IAccessTokenProvider, JwtAccessTokenProvider>();
    }

    /// <summary>
    /// Configuração do provedor compartilhada pela aplicação e pela factory de tempo de design
    /// (migrations), para que as duas gerem exatamente o mesmo modelo.
    /// </summary>
    internal static DbContextOptionsBuilder UseTaskHubNpgsql(this DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention();
}
