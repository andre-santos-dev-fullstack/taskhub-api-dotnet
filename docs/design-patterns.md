# Design Patterns

Cada padrão abaixo resolve um problema concreto do projeto. A última seção lista os padrões que
foram deixados de fora de propósito, e por quê.

| Padrão | Onde | Problema que resolve |
|---|---|---|
| Repository | `Application/Abstractions/Persistence`, `Infrastructure/Persistence/Repositories` | Casos de uso sem dependência do EF Core |
| Unit of Work | `IUnitOfWork` implementado pelo `TaskHubDbContext` | Gravar todas as mudanças do caso de uso numa transação |
| Strategy | `Domain/Tasks/Prioritization` | Algoritmo de urgência diferente por prioridade |
| Factory | `PriorityStrategyFactory` | Escolher a estratégia em tempo de execução, sem `switch` |
| Result | `Application/Common/Results` | Falhas esperadas explícitas no tipo de retorno |
| Dependency Injection | `DependencyInjection.cs` de cada camada | Composição das dependências pelo container nativo |
| Adapter | `IdentityPasswordHasher` | Usar o hasher do Identity sem acoplar o domínio a ele |

## Repository

Uma interface por agregado, declarada na Application, implementada na Infrastructure.

```csharp
// src/TaskHub.Application/Abstractions/Persistence/IProjectRepository.cs
public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<Project>> ListAsync(ListProjectsQuery query, Guid? ownerId, CancellationToken cancellationToken);

    void Add(Project project);
}
```

A implementação concentra o que é detalhe do EF: rastreamento, `AsNoTracking` nas leituras, `ILIKE`
do PostgreSQL, paginação no banco e ordenação estável.

```csharp
// src/TaskHub.Infrastructure/Persistence/Repositories/ProjectRepository.cs
var projects = dbContext.Projects.AsNoTracking();

if (ownerId is { } owner)
{
    projects = projects.Where(p => p.OwnerId == owner);
}
// ... filtros de status e busca ...

return Sort(projects, query.SortBy, query.SortDirection)
    .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
```

**Por que não um repositório genérico:** `IRepository<T>` com `GetAll`, `Update` e `Delete`
exporia operações que nenhum caso de uso deveria fazer (exclusão física, listagem sem filtro de
dono) e esconderia o que cada agregado realmente precisa.

## Unit of Work

O `DbContext` do EF Core já é uma unidade de trabalho: rastreia as mudanças de todos os
repositórios do escopo da requisição e grava tudo numa transação. O projeto não cria uma classe
`UnitOfWork` que apenas repassaria a chamada; o próprio `TaskHubDbContext` implementa a porta.

```csharp
// src/TaskHub.Infrastructure/Persistence/TaskHubDbContext.cs
public sealed class TaskHubDbContext(DbContextOptions<TaskHubDbContext> options) : DbContext(options), IUnitOfWork
{
    async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new PersistenceConflictException(
                "O registro foi alterado por outra requisição. Recarregue e tente novamente.", exception);
        }
        // ... violação de unicidade também vira PersistenceConflictException ...
    }
}
```

A implementação explícita da interface agrega um papel: traduzir as exceções do EF e do Npgsql para
uma exceção da Application, para que a Api responda 409 sem conhecer o provedor de banco.

Repositórios nunca chamam `SaveChanges`. O caso de uso decide o commit:

```csharp
// src/TaskHub.Application/Tasks/Create/CreateTaskHandler.cs
tasks.Add(created.Value);
await unitOfWork.SaveChangesAsync(cancellationToken);
```

Os mesmos repositórios e a Unit of Work recebem a **mesma instância** do DbContext no escopo:

```csharp
// src/TaskHub.Infrastructure/DependencyInjection.cs
services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<TaskHubDbContext>());
```

## Strategy

Cada prioridade calcula a urgência com um **algoritmo** próprio, não só com um peso diferente:

| Estratégia | Algoritmo |
|---|---|
| `LowPriorityStrategy` | Fixa (10); só sobe para 20 quando o prazo vence. Ignora a proximidade de propósito |
| `MediumPriorityStrategy` | 20 fora da última semana, cresce linearmente 2 pontos por dia dentro dela; 50 se vencida |
| `HighPriorityStrategy` | Sobe em degraus: 40 → 60 (uma semana) → 80 (48h) → 100 (vencida) |

```csharp
// src/TaskHub.Domain/Tasks/Prioritization/IPriorityStrategy.cs
public interface IPriorityStrategy
{
    TaskPriority Priority { get; }

    int CalculateUrgencyScore(DateTimeOffset? dueDate, DateTimeOffset now);
}
```

```csharp
// src/TaskHub.Domain/Tasks/Prioritization/HighPriorityStrategy.cs
return remaining switch
{
    _ when remaining < TimeSpan.Zero => BaseScore + OverdueBonus,
    _ when remaining <= TwoDays => BaseScore + WithinTwoDaysBonus,
    _ when remaining <= Week => BaseScore + WithinWeekBonus,
    _ => BaseScore,
};
```

O resultado aparece em toda resposta de tarefa como `urgencyScore`, calculado na leitura (não é
persistido, porque muda com o passar do tempo). Os números são ilustrativos; o que importa é a
ordenação que produzem, como "uma tarefa média vencida passa à frente de uma alta sem prazo",
coberta pelo teste `Strategies_RankOverdueMediumAboveHighWithoutDueDate`.

**Como adicionar uma estratégia:** veja o exemplo `Critical` em
[solid-principles.md](solid-principles.md#o--openclosed-principle).

## Factory

**Justificativa:** a prioridade só é conhecida em tempo de execução, a partir do dado da tarefa.
Sem a factory, cada consumidor teria um `switch` sobre o enum, e cada nova prioridade obrigaria a
editar todos eles.

A factory recebe as estratégias por injeção e valida no construtor que **toda** prioridade tem
**exatamente uma** estratégia:

```csharp
// src/TaskHub.Domain/Tasks/Prioritization/PriorityStrategyFactory.cs
foreach (var strategy in strategies)
{
    if (!byPriority.TryAdd(strategy.Priority, strategy))
    {
        throw new InvalidOperationException(
            $"Mais de uma estratégia registrada para a prioridade {strategy.Priority}.");
    }
}

var missing = Enum.GetValues<TaskPriority>().Where(p => !byPriority.ContainsKey(p)).ToList();
```

A Api resolve a factory na inicialização (`Program.cs`), então uma configuração incompleta
impede a aplicação de subir, em vez de falhar na primeira requisição que listar tarefas.

A factory é o único lugar do projeto onde o padrão foi aplicado. Entidades são criadas por métodos
estáticos `Create` da própria entidade, que validam as invariantes; isso não justifica uma classe
factory separada.

## Result Pattern

Falhas esperadas fazem parte do contrato do caso de uso e por isso aparecem no tipo de retorno:

```csharp
// src/TaskHub.Application/Common/Results/Error.cs
public enum ErrorType { Validation, NotFound, Unauthorized, Forbidden, Conflict }

public sealed record Error(string Code, string Message, ErrorType Type)
{
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; init; } = NoFieldErrors;
    // ...
}
```

Conversões implícitas deixam os handlers legíveis:

```csharp
// src/TaskHub.Application/Users/GetCurrentUser/GetCurrentUserHandler.cs
var user = await users.GetByIdAsync(currentUser.UserId, cancellationToken);

return user is null ? UserErrors.NotFound(currentUser.UserId) : user.ToResponse();
```

A Api traduz cada `ErrorType` para um status HTTP num lugar só:

```csharp
// src/TaskHub.Api/Controllers/ApiControllerBase.cs
internal static int StatusCodeFor(ErrorType type) => type switch
{
    ErrorType.Validation => StatusCodes.Status400BadRequest,
    ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
    ErrorType.Forbidden => StatusCodes.Status403Forbidden,
    ErrorType.NotFound => StatusCodes.Status404NotFound,
    ErrorType.Conflict => StatusCodes.Status409Conflict,
    _ => StatusCodes.Status500InternalServerError,
};
```

**Decisões:**

- **Exceções continuam existindo** para o que é de fato inesperado (banco fora do ar, bug) e para
  corridas entre requisições (`PersistenceConflictException`), que o caso de uso não consegue
  prever. Essas vão ao middleware global.
- **O domínio usa exceções**, porque uma entidade não pode ficar em estado inválido nem por um
  instante. A Application converte essas exceções em `Result` num ponto único, `DomainOperation`.
- **O código do erro é estável** (`project.not_found`, `task.invalid_status_transition`) e vai na
  resposta, para o cliente decidir pelo código e não pelo texto da mensagem.
- **As fábricas ficam na classe não genérica** (`Result.Success(valor)`), para o tipo ser inferido;
  o analisador CA1000 apontou o problema da versão anterior, `Result<T>.Success(valor)`.

## Dependency Injection

Container nativo do ASP.NET Core, com o registro organizado **por camada**: cada uma expõe um
método de extensão, e a Api apenas os compõe.

```csharp
// src/TaskHub.Api/Program.cs
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi();
```

Tempos de vida escolhidos pelo comportamento:

| Tempo de vida | Exemplos | Motivo |
|---|---|---|
| Scoped | DbContext, repositórios, handlers, `ICurrentUser` | Um por requisição; compartilham o mesmo DbContext |
| Singleton | Estratégias, factory, calculador, hasher, emissor de JWT, `TimeProvider` | Sem estado por requisição e thread-safe |

Os handlers chegam aos controllers por `[FromServices]` em cada action, para que cada requisição
resolva apenas o caso de uso que vai executar.

## Adapter

`IdentityPasswordHasher` adapta o `PasswordHasher<TUser>` do ASP.NET Core Identity à porta
`IPasswordHasher` da Application. O projeto aproveita a criptografia auditada do Identity sem levar
junto `UserManager`, tabelas `AspNetUsers` ou o tipo de usuário do Identity:

```csharp
// src/TaskHub.Infrastructure/Security/IdentityPasswordHasher.cs
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly object AnyUser = new();

    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(AnyUser, password);

    public bool Verify(string passwordHash, string providedPassword) =>
        _hasher.VerifyHashedPassword(AnyUser, passwordHash, providedPassword) != PasswordVerificationResult.Failed;
}
```

## Padrões deixados de fora de propósito

| Padrão | Por que não |
|---|---|
| Repositório genérico | Expõe operações que nenhum caso de uso deveria ter; veja Repository acima |
| Classe `UnitOfWork` separada | Só repassaria chamadas ao DbContext, que já é uma unidade de trabalho |
| MediatR / Mediator | Com 16 casos de uso e sem comportamentos transversais por pipeline, a indireção não se paga; chamar o handler direto mantém o fluxo navegável |
| AutoMapper | Os mapeamentos são diretos; código explícito é verificado pelo compilador |
| Specification | Os filtros de listagem cabem em poucas linhas no repositório; não há reuso que justifique |
