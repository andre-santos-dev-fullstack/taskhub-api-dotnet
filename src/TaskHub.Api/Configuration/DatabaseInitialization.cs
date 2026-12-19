using Microsoft.EntityFrameworkCore;
using TaskHub.Infrastructure.Persistence;
using TaskHub.Infrastructure.Persistence.Seeding;

namespace TaskHub.Api.Configuration;

internal static class DatabaseInitialization
{
    public const string ApplyMigrationsKey = "Database:ApplyMigrationsOnStartup";

    /// <summary>Aplica as migrations (se habilitado) e cria o Admin inicial (se configurado).</summary>
    /// <remarks>
    /// Aplicar migrations na inicialização é prático para desenvolvimento e para o Docker Compose
    /// deste portfólio, por isso fica atrás de uma configuração, desligada por padrão. Em produção
    /// com várias instâncias, o recomendado é aplicar antes do deploy (script SQL ou migration
    /// bundle), para que réplicas subindo juntas não disputem o mesmo banco.
    /// </remarks>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        var cancellationToken = app.Lifetime.ApplicationStopping;
        await using var scope = app.Services.CreateAsyncScope();

        if (app.Configuration.GetValue<bool>(ApplyMigrationsKey))
        {
            await scope.ServiceProvider.GetRequiredService<TaskHubDbContext>().Database.MigrateAsync(cancellationToken);
        }

        await scope.ServiceProvider.GetRequiredService<AdminUserSeeder>().SeedAsync(cancellationToken);
    }
}
