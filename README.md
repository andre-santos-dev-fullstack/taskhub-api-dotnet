# TaskHub API

API REST para gerenciamento de projetos e tarefas, construída com **.NET 10 LTS**, **ASP.NET Core**
e **PostgreSQL**.

É um projeto de portfólio técnico: pequeno no escopo de propósito, para que a atenção fique na
qualidade. Ele demonstra Clean Architecture, os cinco princípios SOLID com exemplos reais,
Design Patterns aplicados com justificativa, autenticação JWT, boas práticas de APIs REST e uma
suíte de testes que roda contra um PostgreSQL real.

## Destaques

- **Quatro camadas com dependências apontando para dentro**: o Domain não referencia nenhum pacote.
- **Regras de negócio no domínio**: máquina de estados das tarefas, projeto arquivado não recebe
  tarefas, prazo não pode estar no passado, registro excluído é imutável.
- **Strategy + Factory** para urgência por prioridade, extensível sem editar código existente.
- **Result Pattern** com códigos de erro estáveis e respostas em ProblemDetails (RFC 9457).
- **Segurança**: autenticação exigida por padrão, papéis `User`/`Admin`, permissão por dono do
  recurso, hash PBKDF2 do Identity, nenhum segredo no repositório.
- **PostgreSQL de verdade**: constraints, índices parciais, exclusão lógica e concorrência
  otimista pela coluna `xmin`.
- **188 testes**: 157 unitários e 31 de integração (API inteira + PostgreSQL via Testcontainers).
- **Docker Compose** com health checks, volume persistente e imagem sem root.

## Stack

| Área | Tecnologia |
|---|---|
| Linguagem / runtime | C# 14, .NET 10 LTS |
| Web | ASP.NET Core Web API, Swagger (Swashbuckle) |
| Persistência | Entity Framework Core 10, PostgreSQL 17 (Npgsql), migrations |
| Segurança | JWT Bearer, `PasswordHasher` do ASP.NET Core Identity |
| Validação | FluentValidation |
| Testes | xUnit, NSubstitute, WebApplicationFactory, Testcontainers |
| Infra | Docker, Docker Compose |
| Qualidade | Nullable reference types, analisadores .NET (`latest-recommended`), warnings como erro |

## Arquitetura

```mermaid
flowchart LR
    Client([Cliente HTTP]) --> Api

    subgraph Api[TaskHub.Api]
        Controllers --> Handlers
    end
    subgraph App[TaskHub.Application]
        Handlers[Casos de uso] --> Ports[[Interfaces:<br/>repositórios, Unit of Work,<br/>hash, token, usuário atual]]
    end
    subgraph Dom[TaskHub.Domain]
        Entities[Entidades e regras<br/>Estratégias de prioridade]
    end
    subgraph Infra[TaskHub.Infrastructure]
        Impl[EF Core, repositórios,<br/>Identity hasher, JWT]
    end

    Handlers --> Entities
    Impl -. implementa .-> Ports
    Impl --> DB[(PostgreSQL)]
```

| Projeto | Responsabilidade |
|---|---|
| `TaskHub.Domain` | Entidades, enums, invariantes, máquina de estados, estratégias de prioridade, exceções de domínio |
| `TaskHub.Application` | Casos de uso, DTOs, validação, Result Pattern e as interfaces que a Infrastructure implementa |
| `TaskHub.Infrastructure` | EF Core, PostgreSQL, migrations, repositórios, hash de senha, JWT, seed do Admin |
| `TaskHub.Api` | Controllers, autenticação e autorização, tratamento de erros, Swagger, health checks |
| `TaskHub.Tests` | Testes unitários e de integração |

Detalhes, fluxo de uma requisição e trade-offs em [docs/architecture.md](docs/architecture.md).

## Estrutura

```
TaskHub/
├── src/
│   ├── TaskHub.Domain/           Common, Exceptions, Users, Projects, Tasks (+ Prioritization)
│   ├── TaskHub.Application/      Abstractions, Common, Users, Projects, Tasks (um diretório por caso de uso)
│   ├── TaskHub.Infrastructure/   Persistence (DbContext, Configurations, Repositories, Migrations, Seeding), Security
│   └── TaskHub.Api/              Controllers, Configuration, ErrorHandling, Security
├── tests/
│   └── TaskHub.Tests/            Domain, Application, Infrastructure, Api, Integration
├── docs/                         Documentação técnica
├── infrastructure/docker/        Dockerfile da API
├── docker-compose.yml
├── .env.example
├── Directory.Build.props         Configurações comuns de build e análise estática
├── global.json
└── TaskHub.sln
```

## Princípios SOLID

| Princípio | Onde aparece |
|---|---|
| **S**ingle Responsibility | Um handler por caso de uso; controllers sem regra; regra de acesso só no `ProjectAccessService` |
| **O**pen/Closed | Nova prioridade = valor no enum + uma classe de estratégia, sem editar nenhum código existente |
| **L**iskov Substitution | Estratégias intercambiáveis; o mesmo handler roda com o DbContext real e com substitutos nos testes |
| **I**nterface Segregation | Repositórios por agregado (sem `IRepository<T>`); `IPasswordHasher`, `IAccessTokenProvider` e `ICurrentUser` separados |
| **D**ependency Inversion | A Application declara as interfaces; a Infrastructure as implementa; o `Program.cs` compõe |

Exemplos de código para cada um em [docs/solid-principles.md](docs/solid-principles.md).

## Design Patterns

| Padrão | Uso |
|---|---|
| Repository | Uma interface por agregado, implementada com EF Core |
| Unit of Work | O próprio `DbContext` implementa `IUnitOfWork`, sem classe intermediária |
| Strategy | Algoritmo de urgência por prioridade (`Low`, `Medium`, `High`) |
| Factory | `PriorityStrategyFactory` escolhe a estratégia sem `switch` e valida a configuração na inicialização |
| Result | Falhas esperadas no tipo de retorno, convertidas em ProblemDetails |
| Dependency Injection | Container nativo, registro organizado por camada |
| Adapter | `IdentityPasswordHasher` adapta o hasher do Identity à porta da Application |

Justificativas, e os padrões deixados de fora de propósito, em
[docs/design-patterns.md](docs/design-patterns.md).

## Autenticação JWT

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as TaskHub API
    C->>A: POST /api/v1/auth/login
    A-->>C: accessToken (JWT HS256, 60 min)
    C->>A: GET /api/v1/projects + Authorization: Bearer
    A->>A: valida assinatura, emissor, audiência, expiração
    A-->>C: 200 / 401 / 403
```

- Todo endpoint exige autenticação, exceto cadastro, login e health checks (política de fallback).
- Papéis `User` e `Admin`: o usuário acessa os próprios projetos; o Admin, qualquer um.
- O cadastro sempre cria `User`; o primeiro Admin vem do seed configurado por variáveis de ambiente.
- Chave de assinatura fora do repositório, validada na inicialização (mínimo de 32 bytes).

Detalhes em [docs/authentication.md](docs/authentication.md).

## Modelo de dados

```mermaid
erDiagram
    users ||--o{ projects : "é dono de"
    projects ||--o{ tasks : "contém"
    users {
        uuid id PK "UUID v7"
        varchar email "único"
        varchar role "User | Admin"
    }
    projects {
        uuid id PK
        uuid owner_id FK
        varchar status "Active | Archived"
    }
    tasks {
        uuid id PK
        uuid project_id FK
        varchar priority "Low | Medium | High"
        varchar status "Todo | InProgress | Done | Cancelled"
        timestamptz due_date
    }
```

Todas as tabelas têm `created_at`, `updated_at` e `deleted_at` (exclusão lógica). Constraints,
índices e concorrência otimista em [docs/database.md](docs/database.md).

## Endpoints

| Método | Rota | Descrição |
|---|---|---|
| POST | `/api/v1/auth/register` | Cadastro (público) |
| POST | `/api/v1/auth/login` | Login (público) |
| GET / PUT | `/api/v1/auth/me` | Perfil do usuário autenticado |
| GET / POST | `/api/v1/projects` | Lista (paginação, filtros, ordenação) / cria |
| GET / PUT / DELETE | `/api/v1/projects/{id}` | Consulta / atualiza / exclui |
| GET / POST | `/api/v1/projects/{projectId}/tasks` | Lista / cria tarefas |
| GET / PUT / DELETE | `/api/v1/projects/{projectId}/tasks/{taskId}` | Consulta / atualiza / exclui |
| PATCH | `/api/v1/projects/{projectId}/tasks/{taskId}/status` | Altera status |
| PATCH | `/api/v1/projects/{projectId}/tasks/{taskId}/priority` | Altera prioridade |
| GET | `/health/live`, `/health/ready` | Health checks (públicos) |

Parâmetros, corpos de requisição e respostas em [docs/api-endpoints.md](docs/api-endpoints.md).

## Exemplos de requisições

```bash
# Cadastro
curl -X POST http://localhost:8080/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d '{"name":"Ana","email":"ana@mail.com","password":"SenhaForte1"}'

# Login (guarde o accessToken)
TOKEN=$(curl -s -X POST http://localhost:8080/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"ana@mail.com","password":"SenhaForte1"}' | jq -r .accessToken)

# Criar projeto
curl -X POST http://localhost:8080/api/v1/projects \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"name":"Portfólio","description":"API de tarefas"}'

# Criar tarefa (troque PROJECT_ID pelo id devolvido acima)
curl -X POST http://localhost:8080/api/v1/projects/PROJECT_ID/tasks \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"title":"Escrever README","priority":"High","dueDate":"2030-01-31T18:00:00Z"}'

# Mudar o status
curl -X PATCH http://localhost:8080/api/v1/projects/PROJECT_ID/tasks/TASK_ID/status \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"status":"InProgress"}'

# Listar tarefas por prioridade
curl "http://localhost:8080/api/v1/projects/PROJECT_ID/tasks?sortBy=Priority&sortDirection=Desc" \
  -H "Authorization: Bearer $TOKEN"
```

Erros seguem a RFC 9457, com um código estável:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Transição de status inválida: Todo → Done.",
  "code": "task.invalid_status_transition",
  "traceId": "0HN8..."
}
```

## Executar com Docker

Pré-requisito: Docker com Docker Compose.

```bash
cp .env.example .env    # preencha POSTGRES_PASSWORD, JWT_SIGNING_KEY e ADMIN_PASSWORD
docker compose up -d --build
```

Sobe o PostgreSQL 17 (com volume persistente) e a API, que só inicia depois que o banco está
saudável, aplica as migrations e cria o Admin definido no `.env`. Se faltar algum segredo
obrigatório, o Compose recusa subir e diz qual.

| Endereço | O quê |
|---|---|
| http://localhost:8080/swagger | Swagger UI (clique em *Authorize* e cole o `accessToken`) |
| http://localhost:8080/health/ready | Health check (API + banco) |

```bash
docker compose ps                 # estado e health dos serviços
docker compose logs -f api        # logs da API
docker compose down               # para os containers (mantém os dados)
docker compose down -v            # para e apaga o volume do banco
```

## Executar sem Docker para a API

Pré-requisitos: .NET SDK 10.0 (qualquer versão a partir de 10.0.100, conforme `global.json`) e um
PostgreSQL acessível. Os segredos de desenvolvimento ficam em `dotnet user-secrets`, fora do
repositório:

```bash
dotnet user-secrets set "ConnectionStrings:TaskHub" "Host=localhost;Port=5432;Database=taskhub;Username=taskhub;Password=<senha>" --project src/TaskHub.Api
dotnet user-secrets set "Jwt:SigningKey" "<chave com pelo menos 32 caracteres>" --project src/TaskHub.Api
dotnet user-secrets set "Seed:Admin:Email" "admin@taskhub.local" --project src/TaskHub.Api
dotnet user-secrets set "Seed:Admin:Password" "<senha forte>" --project src/TaskHub.Api
dotnet run --project src/TaskHub.Api
```

Em `Development`, as migrations são aplicadas na inicialização e o Swagger fica em `/swagger`.

## Testes

```bash
dotnet test                                      # todos (os de integração precisam de Docker)
dotnet test --filter "Category!=Integration"     # só os unitários, sem Docker
dotnet test --filter "Category=Integration"      # só os de integração
```

| Suíte | Quantidade | O que cobre |
|---|---|---|
| Domain | 77 | Entidades, invariantes, matriz completa de transições de status, estratégias e factory |
| Application | 59 | Casos de uso com NSubstitute, validadores, Result Pattern, composição da injeção de dependência |
| Infrastructure | 15 | Hash de senha, emissão e validação de JWT, opções, escape da busca |
| Api | 6 | Mapeamento de erros para status HTTP |
| Integração | 31 | API inteira contra PostgreSQL real: autenticação e JWT, CRUD, autorização por usuário, filtros, ordenação, concorrência, unicidade |

Os testes de integração sobem a API com `WebApplicationFactory` contra um PostgreSQL 17 criado e
descartado pelo Testcontainers. O Docker precisa estar acessível ao processo de teste; no Windows
com o Docker apenas dentro do WSL, rode a suíte de dentro do WSL.

## Documentação

| Documento | Conteúdo |
|---|---|
| [architecture.md](docs/architecture.md) | Camadas, fluxo de uma requisição, validação, erros, trade-offs e limitações |
| [solid-principles.md](docs/solid-principles.md) | Os cinco princípios com exemplos do código |
| [design-patterns.md](docs/design-patterns.md) | Padrões aplicados, justificativas e padrões evitados |
| [authentication.md](docs/authentication.md) | JWT, senhas, papéis, permissões, segredos e limitações |
| [database.md](docs/database.md) | Modelo, convenções, constraints, índices, concorrência e migrations |
| [api-endpoints.md](docs/api-endpoints.md) | Referência dos endpoints, exemplos e formato de erros |

## Licença

Distribuído sob a licença MIT. Veja [LICENSE](LICENSE).
