using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Users.Register;
using TaskHub.Domain.Users;

namespace TaskHub.Infrastructure.Persistence.Seeding;

/// <summary>Credenciais do Admin inicial, lidas da seção <c>Seed:Admin</c> (variáveis de ambiente).</summary>
public sealed class AdminSeedOptions
{
    public const string SectionName = "Seed:Admin";

    public string? Email { get; init; }

    public string? Password { get; init; }

    public string Name { get; init; } = "Administrador";
}

/// <summary>
/// Cria o primeiro Admin. É o único caminho para existir um Admin, já que o cadastro público
/// sempre atribui o papel User.
/// </summary>
/// <remarks>
/// Idempotente: se o e-mail já existe, não faz nada, então pode rodar a cada inicialização. Sem
/// <c>Seed:Admin:Email</c> configurado, também não faz nada. A senha passa pelas mesmas regras do
/// cadastro público, para que um Admin não tenha senha mais fraca que um usuário comum.
/// </remarks>
public sealed partial class AdminUserSeeder(
    TaskHubDbContext dbContext,
    IPasswordHasher passwordHasher,
    IOptions<AdminSeedOptions> options,
    TimeProvider clock,
    ILogger<AdminUserSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var seed = options.Value;

        if (string.IsNullOrWhiteSpace(seed.Email))
        {
            LogSeedSkipped(logger);
            return;
        }

        var request = new RegisterUserRequest(seed.Name, seed.Email, seed.Password ?? string.Empty);
        var validation = await new RegisterUserRequestValidator().ValidateAsync(request, cancellationToken);

        if (!validation.IsValid)
        {
            throw new InvalidOperationException(
                $"Configuração {AdminSeedOptions.SectionName} inválida: {validation}");
        }

        var email = User.NormalizeEmail(seed.Email);

        if (await dbContext.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return;
        }

        dbContext.Users.Add(User.Create(seed.Name, email, passwordHasher.Hash(request.Password), UserRole.Admin, clock.GetUtcNow()));
        await dbContext.SaveChangesAsync(cancellationToken);

        LogAdminCreated(logger, email);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seed do Admin ignorado: Seed:Admin:Email não configurado.")]
    private static partial void LogSeedSkipped(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Usuário Admin {Email} criado pelo seed.")]
    private static partial void LogAdminCreated(ILogger logger, string email);
}
