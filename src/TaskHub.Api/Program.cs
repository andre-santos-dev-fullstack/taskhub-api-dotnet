using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using TaskHub.Api.Configuration;
using TaskHub.Application;
using TaskHub.Domain.Tasks.Prioritization;
using TaskHub.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Composition root: o único ponto que conhece todas as camadas. Cada uma registra as próprias
// dependências; a Api só as compõe.
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi();

var app = builder.Build();

// Converte exceções não tratadas (via GlobalExceptionHandler) e respostas de erro sem corpo,
// como o 401 do JwtBearer, em ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "TaskHub API");
}

// Sem UseHttpsRedirection: no container a API escuta HTTP, e o TLS termina no proxy reverso ou
// no balanceador à frente dela.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Liveness: o processo responde. Readiness: além disso, alcança o banco.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(ApiServiceCollectionExtensions.ReadyTag),
}).AllowAnonymous();

// Singletons são criados no primeiro uso. A factory valida no construtor que toda prioridade tem
// estratégia; resolvê-la aqui faz uma configuração incompleta impedir a subida, em vez de falhar
// na primeira requisição que listar tarefas.
app.Services.GetRequiredService<PriorityStrategyFactory>();

await app.InitializeDatabaseAsync();
await app.RunAsync();

/// <summary>
/// Exposto como parcial para que <c>WebApplicationFactory&lt;Program&gt;</c>
/// consiga referenciá-lo nos testes de integração.
/// </summary>
public partial class Program;
