using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskHub.Infrastructure.Persistence;

/// <summary>
/// Usada apenas pelas ferramentas do EF Core (<c>dotnet ef</c>), para que as migrations sejam
/// geradas a partir desta camada sem precisar inicializar a Api.
/// </summary>
/// <remarks>
/// Gerar uma migration não abre conexão, então sem configuração vale um endereço local sem senha.
/// Para aplicar uma migration (<c>dotnet ef database update</c>), defina
/// <c>ConnectionStrings__TaskHub</c> no ambiente: nenhuma credencial fica no código.
/// </remarks>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TaskHubDbContext>
{
    private const string LocalFallback = "Host=localhost;Port=5432;Database=taskhub";

    public TaskHubDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable($"ConnectionStrings__{DependencyInjection.ConnectionStringName}")
            ?? LocalFallback;

        var options = new DbContextOptionsBuilder<TaskHubDbContext>();
        options.UseTaskHubNpgsql(connectionString);

        return new TaskHubDbContext(options.Options);
    }
}
