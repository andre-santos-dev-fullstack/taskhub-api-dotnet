using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace TaskHub.Tests.Integration;

/// <summary>
/// Sobe a API inteira em memória (<see cref="WebApplicationFactory{TEntryPoint}"/>) apontando para
/// um PostgreSQL real em container (Testcontainers).
/// </summary>
/// <remarks>
/// Banco real em vez de provedor em memória: os testes passam pelas mesmas constraints, índices,
/// filtros de exclusão lógica, ILIKE e concorrência por xmin que a produção. Um provedor em memória
/// aceitaria consultas que o PostgreSQL recusa e esconderia exatamente o tipo de erro que estes
/// testes existem para pegar.
/// <para>
/// Um container por execução da suíte (fixture de coleção), e não por teste: cada teste isola seus
/// dados com e-mails únicos, o que mantém a suíte rápida sem estado compartilhado entre testes.
/// </para>
/// </remarks>
public sealed class TaskHubApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@taskhub.test";
    public const string AdminPassword = "AdminForte123";

    // Valores apenas de teste, válidos só dentro deste processo e deste container descartável.
    public const string JwtIssuer = "taskhub-tests";
    public const string JwtAudience = "taskhub-tests-clients";
    public const string JwtSigningKey = "chave-de-integracao-com-mais-de-32-bytes!";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync() => await _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting entra antes de o Program.cs ler a configuração, então a connection string e a
        // chave já estão lá quando AddInfrastructure as consulta.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:TaskHub", _database.GetConnectionString());
        builder.UseSetting("Jwt:Issuer", JwtIssuer);
        builder.UseSetting("Jwt:Audience", JwtAudience);
        builder.UseSetting("Jwt:SigningKey", JwtSigningKey);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Seed:Admin:Email", AdminEmail);
        builder.UseSetting("Seed:Admin:Password", AdminPassword);
    }
}

[CollectionDefinition(Name)]
public sealed class IntegrationTestGroup : ICollectionFixture<TaskHubApiFactory>
{
    public const string Name = "Integração (API + PostgreSQL)";
}
