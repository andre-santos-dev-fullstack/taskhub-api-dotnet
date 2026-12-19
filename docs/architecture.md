# Arquitetura

O TaskHub segue Clean Architecture de forma pragmática: as camadas e a regra de dependência são
respeitadas à risca, mas sem cerimônia que não pague o próprio custo (não há MediatR, AutoMapper,
repositório genérico nem uma classe de Unit of Work que apenas repasse chamadas ao EF Core).

## Camadas e regra de dependência

```mermaid
flowchart TB
    subgraph Api["TaskHub.Api — HTTP"]
        Controllers
        Middleware["Exception handler / ProblemDetails"]
        HttpCurrentUser
    end
    subgraph Application["TaskHub.Application — casos de uso"]
        Handlers
        Ports["Portas: repositórios, IUnitOfWork,<br/>IPasswordHasher, IAccessTokenProvider, ICurrentUser"]
        Result["Result Pattern"]
    end
    subgraph Domain["TaskHub.Domain — regras de negócio"]
        Entities["User, Project, TaskItem"]
        Strategies["Estratégias de prioridade"]
    end
    subgraph Infrastructure["TaskHub.Infrastructure — detalhes"]
        DbContext["TaskHubDbContext (EF Core + PostgreSQL)"]
        Repositories
        Security["PasswordHasher do Identity, JWT"]
    end

    Api --> Application
    Api -. "só no composition root" .-> Infrastructure
    Application --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
```

| Projeto | Depende de | Responsabilidade |
|---|---|---|
| `TaskHub.Domain` | nada | Entidades, enums, invariantes, máquina de estados, estratégias de prioridade, exceções de domínio |
| `TaskHub.Application` | Domain | Casos de uso, DTOs, validação de entrada, Result Pattern, **interfaces** (portas) que a Infrastructure implementa |
| `TaskHub.Infrastructure` | Application, Domain | EF Core, PostgreSQL, migrations, repositórios, hash de senha, emissão de JWT, seed |
| `TaskHub.Api` | Application, Infrastructure | Controllers, autenticação/autorização, tratamento de erros, Swagger, health checks, composição |
| `TaskHub.Tests` | todos | Unitários (Domain, Application, Infrastructure, Api) e integração (API + PostgreSQL real) |

O Domain não referencia nenhum pacote. A Application não conhece EF Core, Npgsql nem ASP.NET
Core. A Api referencia a Infrastructure apenas para o `Program.cs` chamar `AddInfrastructure`;
nenhum controller usa um tipo da Infrastructure.

```csharp
// src/TaskHub.Api/Program.cs — o único ponto que conhece todas as camadas
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi();
```

## Fluxo de uma requisição

Exemplo: `PATCH /api/v1/projects/{projectId}/tasks/{taskId}/status`.

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant MW as JwtBearer + Authorization
    participant Ctrl as TasksController
    participant H as ChangeTaskStatusHandler
    participant V as Validator (FluentValidation)
    participant A as TaskAccessService
    participant R as Repositórios
    participant D as TaskItem (Domain)
    participant U as IUnitOfWork (DbContext)

    C->>MW: Authorization: Bearer <jwt>
    MW->>Ctrl: usuário autenticado (ou 401)
    Ctrl->>H: HandleAsync(projectId, taskId, request)
    H->>V: formato válido?
    V-->>H: erro de campo → Result 400
    H->>A: projeto acessível? tarefa existe?
    A->>R: GetByIdAsync(projectId) / GetByIdAsync(projectId, taskId)
    A-->>H: 404 / 403 ou a tarefa
    H->>D: ChangeStatus(status, now)
    D-->>H: transição inválida → Result 409
    H->>U: SaveChangesAsync
    U-->>H: conflito de concorrência → exceção → 409 no middleware
    H-->>Ctrl: Result<TaskResponse>
    Ctrl-->>C: 200 JSON ou ProblemDetails
```

O controller não tem regra: recebe, delega e traduz.

```csharp
// src/TaskHub.Api/Controllers/TasksController.cs
[HttpPatch("{taskId:guid}/status")]
public async Task<ActionResult<TaskResponse>> ChangeStatus(
    Guid projectId,
    Guid taskId,
    ChangeTaskStatusRequest request,
    [FromServices] ChangeTaskStatusHandler handler,
    CancellationToken cancellationToken) =>
    OkOrProblem(await handler.HandleAsync(projectId, taskId, request, cancellationToken));
```

## Três camadas de validação

Cada camada valida o que é dela, e nenhuma confia cegamente na anterior.

| Onde | O quê | Falha vira |
|---|---|---|
| FluentValidation (Application) | Formato da entrada: obrigatórios, tamanhos, e-mail, força da senha, enums, paginação | 400 com erros por campo |
| Entidades (Domain) | Invariantes que dependem de estado ou do tempo: transições de status, prazo no passado, projeto arquivado, registro excluído | 400 ou 409 |
| PostgreSQL (constraints) | Última barreira, inclusive contra outros clientes do banco e corridas entre requisições: unicidade, FKs, check constraints | 409 |

Exemplo da regra que só o domínio pode decidir, porque depende do estado atual:

```csharp
// src/TaskHub.Domain/Tasks/TaskItem.cs
public void ChangeStatus(TaskItemStatus status, DateTimeOffset now)
{
    EnsureNotDeleted();
    Guard.Defined(status, "Status");

    if (Status == status)
    {
        return;
    }

    if (!TaskStatusTransitions.CanTransition(Status, status))
    {
        throw new InvalidStatusTransitionException(Status.ToString(), status.ToString());
    }

    Status = status;
    Touch(now);
}
```

## Tratamento de erros

- **Falhas esperadas** (validação, inexistente, sem permissão, conflito de regra) voltam como
  `Result` e são convertidas em ProblemDetails pela `ApiControllerBase`, com um código estável
  em `code` (por exemplo `task.invalid_status_transition`).
- **Exceções de domínio** são convertidas em `Result` num ponto único, `DomainOperation`, e
  nunca escapam de um caso de uso.
- **O inesperado** chega ao `GlobalExceptionHandler`: conflitos de persistência viram 409, e o
  resto vira 500 com mensagem genérica e `traceId`. Detalhes da exceção só são anexados à resposta
  em `Development`.

## Decisões e trade-offs

| Decisão | Motivo | Custo aceito |
|---|---|---|
| Um handler por caso de uso, sem MediatR | Cada classe tem uma responsabilidade e o fluxo é navegável com "ir para definição" | Sem pipeline genérico; validação é chamada explicitamente em cada handler |
| Handlers sem interface | Não há segunda implementação; interfaces ficam nas fronteiras com a Infrastructure | Controllers dependem de classes concretas da Application (mesma direção de dependência) |
| Mapeamento manual | Tipos diretos; o compilador verifica o mapeamento | Algumas linhas a mais por DTO |
| `TaskItem` em vez de `Task` | Evita colisão com `System.Threading.Tasks.Task` | Nome da entidade difere do nome da tabela (`tasks`) |
| Instante atual por parâmetro (`TimeProvider` na Application) | Domínio determinístico e testável | Assinaturas recebem `now` |
| UUID v7 gerado no domínio | Ordenado no tempo: inserções no fim do índice B-tree | O banco nunca gera a chave |
| Tarefas não são marcadas ao excluir o projeto | Toda tarefa é alcançada pelo projeto; excluí-lo já as torna inacessíveis, e o dado fica preservado | Tarefas de projetos excluídos continuam com `deleted_at` nulo |

## Limitações conhecidas

- **Sem refresh token nem revogação**: fora do escopo desta versão (veja `authentication.md`).
- **Migrations na inicialização** ficam atrás de `Database:ApplyMigrationsOnStartup`, ligado só em
  Development e no Docker Compose. Em produção com várias réplicas, o recomendado é aplicar antes
  do deploy (script SQL ou migration bundle).
- **Log da primeira migration**: num banco vazio, o EF Core registra uma falha ao consultar a tabela
  de histórico antes de criá-la. É o comportamento padrão do EF Core e não indica erro.
- **DataProtection**: o ASP.NET Core avisa que as chaves ficam dentro do container. A API não
  protege nenhum dado com elas (autenticação é só JWT, sem cookies), então nada se perde quando o
  container é recriado.
