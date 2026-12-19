# Princípios SOLID no TaskHub

Cada seção aponta onde o princípio aparece no código e o que se ganharia ou perderia sem ele.

## S — Single Responsibility Principle

> Uma classe deve ter um único motivo para mudar.

**Um handler por caso de uso.** `CreateTaskHandler` só cria tarefas; mudar a regra de criação não
mexe em listagem, exclusão ou mudança de status, que vivem em classes próprias
(`src/TaskHub.Application/Tasks/*/`).

**Controllers finos.** Recebem a requisição, chamam o handler e traduzem o resultado. Nenhuma regra
de negócio:

```csharp
// src/TaskHub.Api/Controllers/ProjectsController.cs
[HttpGet("{id:guid}")]
public async Task<ActionResult<ProjectResponse>> GetById(
    Guid id,
    [FromServices] GetProjectByIdHandler handler,
    CancellationToken cancellationToken) =>
    OkOrProblem(await handler.HandleAsync(id, cancellationToken));
```

**A regra de acesso tem dono.** "O dono acessa; o Admin acessa qualquer projeto" está num lugar só,
e todos os casos de uso de projeto e de tarefa passam por ela:

```csharp
// src/TaskHub.Application/Projects/ProjectAccessService.cs
public async Task<Result<Project>> GetAccessibleAsync(Guid projectId, CancellationToken cancellationToken)
{
    var project = await projects.GetByIdAsync(projectId, cancellationToken);

    if (project is null)
    {
        return ProjectErrors.NotFound(projectId);
    }

    if (!currentUser.IsAdmin && !project.IsOwnedBy(currentUser.UserId))
    {
        return ProjectErrors.Forbidden(projectId);
    }

    return project;
}
```

Outros exemplos: `TaskResponseMapper` só monta a resposta da tarefa; `DomainOperation` só converte
exceções de domínio em `Result`; cada entidade tem sua própria `IEntityTypeConfiguration`.

## O — Open/Closed Principle

> Aberto para extensão, fechado para modificação.

**Estratégias de prioridade.** Adicionar uma prioridade `Critical` exige só duas coisas: o valor no
enum e uma classe nova. Nenhum código existente é editado:

```csharp
// 1. src/TaskHub.Domain/Tasks/TaskPriority.cs
public enum TaskPriority { Low = 0, Medium = 1, High = 2, Critical = 3 }

// 2. Uma classe nova, em qualquer arquivo do Domain
public sealed class CriticalPriorityStrategy : IPriorityStrategy
{
    public TaskPriority Priority => TaskPriority.Critical;

    public int CalculateUrgencyScore(DateTimeOffset? dueDate, DateTimeOffset now) => 200;
}
```

O que faz isso funcionar sem tocar em mais nada:

- **Registro por varredura**: a Application registra toda implementação de `IPriorityStrategy`
  que encontrar no assembly do Domain.

  ```csharp
  // src/TaskHub.Application/DependencyInjection.cs
  var strategyTypes = typeof(IPriorityStrategy).Assembly
      .GetTypes()
      .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IPriorityStrategy)));
  ```

- **Factory sem `switch`**: a `PriorityStrategyFactory` indexa as estratégias recebidas por
  injeção; não conhece nenhuma classe concreta.
- **Consumidor desacoplado**: `TaskUrgencyCalculator` só fala com a factory e com a interface.
- **Ordenação no banco gerada a partir do enum**: o `CASE` que ordena prioridade (gravada como
  texto) é montado dos próprios valores do enum, então `Critical` já sai ordenada certo.

  ```csharp
  // src/TaskHub.Infrastructure/Persistence/Repositories/TaskRepository.cs
  foreach (var value in Enum.GetValues<TEnum>())
  {
      body = Expression.Condition(
          Expression.Equal(selector.Body, Expression.Constant(value)),
          Expression.Constant((int)(object)value),
          body);
  }
  ```

- **Rede de segurança**: se o valor for adicionado ao enum e a classe for esquecida, a factory
  lança exceção na inicialização da aplicação, e o teste `Factory_ResolvesAStrategyForEveryPriority`
  falha.

A mudança de schema (a check constraint de `priority` passa a aceitar `'Critical'`) é feita por uma
migration nova, como toda evolução de banco.

**Máquina de estados como dados.** `TaskStatusTransitions` declara as transições numa tabela; mudar
o fluxo é editar dados, não lógica condicional espalhada.

## L — Liskov Substitution Principle

> Uma implementação deve poder substituir sua abstração sem quebrar quem a usa.

**Estratégias intercambiáveis.** Toda `IPriorityStrategy` cumpre o mesmo contrato: devolve uma
pontuação para qualquer prazo, inclusive nulo, sem lançar exceção nem exigir pré-condições extras.
O `TaskUrgencyCalculator` trata todas igualmente:

```csharp
// src/TaskHub.Domain/Tasks/Prioritization/TaskUrgencyCalculator.cs
return task.IsClosed
    ? 0
    : strategies.GetStrategy(task.Priority).CalculateUrgencyScore(task.DueDate, now);
```

**Portas substituíveis.** O mesmo `ChangeTaskStatusHandler` roda com o `TaskHubDbContext` real na
produção e com um substituto do NSubstitute nos testes, sem nenhum ajuste. O teste
`DependencyInjectionTests` monta o container da Application inteiro com substitutos para todas as
portas e resolve todos os handlers.

**`Result<T>` é um `Result`.** Onde se espera um `Result`, um `Result<T>` funciona com o mesmo
significado de `IsSuccess` e `Error`:

```csharp
// src/TaskHub.Application/Projects/Delete/DeleteProjectHandler.cs
var deleted = DomainOperation.Run(() => accessible.Value.Delete(clock.GetUtcNow()));

if (deleted.IsFailure)
{
    return deleted;
}
```

## I — Interface Segregation Principle

> Clientes não devem depender de métodos que não usam.

**Repositórios por agregado, sem `IRepository<T>` genérico.** Cada interface tem só o que os casos
de uso usam. Não existe `Update` nem `Delete` genéricos: alterações são feitas pelos métodos das
entidades e gravadas pela Unit of Work, e a exclusão é lógica.

```csharp
// src/TaskHub.Application/Abstractions/Persistence/ITaskRepository.cs
public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(Guid projectId, Guid taskId, CancellationToken cancellationToken);

    Task<PagedResult<TaskItem>> ListAsync(Guid projectId, ListTasksQuery query, CancellationToken cancellationToken);

    void Add(TaskItem task);
}
```

**Segurança em interfaces separadas.** O cadastro precisa de hash, o login de hash e de token. Em
vez de um `IAuthService` com tudo, são três interfaces pequenas:

```csharp
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string passwordHash, string providedPassword);
}

public interface IAccessTokenProvider
{
    AccessToken Create(User user);
}

public interface ICurrentUser
{
    Guid UserId { get; }
    bool IsAdmin { get; }
}
```

`RegisterUserHandler` depende de `IPasswordHasher` e não sabe que existe JWT; `GetCurrentUserHandler`
depende só de `ICurrentUser` e do repositório.

**`IUnitOfWork` com um único método** (`SaveChangesAsync`): é tudo o que a Application precisa do
DbContext.

## D — Dependency Inversion Principle

> Módulos de alto nível não dependem de módulos de baixo nível; ambos dependem de abstrações.

A Application **declara** as interfaces de que precisa; a Infrastructure as **implementa**. A seta
de dependência aponta da Infrastructure para a Application, ao contrário do fluxo de chamada.

```mermaid
flowchart LR
    subgraph Application
        H[RegisterUserHandler] --> IPH[IPasswordHasher]
        H --> IUR[IUserRepository]
        H --> IUoW[IUnitOfWork]
    end
    subgraph Infrastructure
        IdentityPasswordHasher -. implementa .-> IPH
        UserRepository -. implementa .-> IUR
        TaskHubDbContext -. implementa .-> IUoW
    end
```

```csharp
// src/TaskHub.Application/Users/Register/RegisterUserHandler.cs — só abstrações
public sealed class RegisterUserHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IValidator<RegisterUserRequest> validator,
    TimeProvider clock)
```

```csharp
// src/TaskHub.Infrastructure/DependencyInjection.cs — a ligação concreta
services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<TaskHubDbContext>());
services.AddScoped<IUserRepository, UserRepository>();
services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
services.AddSingleton<IAccessTokenProvider, JwtAccessTokenProvider>();
```

As implementações da Infrastructure são `internal`: fora da própria camada, só se chega a elas pela
injeção de dependência.

O tempo também é uma dependência invertida: os handlers recebem `TimeProvider` em vez de ler
`DateTime.UtcNow`, e os testes passam um relógio fixo (`FixedTimeProvider`).
