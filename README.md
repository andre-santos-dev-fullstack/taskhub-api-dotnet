# TaskHub API

API REST para gerenciamento de projetos e tarefas, construída com **.NET 10 LTS** e **ASP.NET Core**.

Projeto de portfólio técnico: o foco não é produto, e sim demonstrar Clean Architecture,
princípios SOLID, Design Patterns aplicados com justificativa, autenticação JWT e boas
práticas de APIs REST.

## Stack

| Área | Tecnologia |
|---|---|
| Linguagem / runtime | C#, .NET 10 LTS |
| Web | ASP.NET Core Web API, Swagger (Swashbuckle) |
| Persistência | Entity Framework Core 10, PostgreSQL 16+ (Npgsql) |
| Segurança | JWT Bearer, hash de senha do ASP.NET Core Identity |
| Validação | FluentValidation |
| Testes | xUnit, NSubstitute, WebApplicationFactory, Testcontainers |
| Infra | Docker, Docker Compose |

## Arquitetura

```mermaid
flowchart LR
    Api[TaskHub.Api] --> Application[TaskHub.Application]
    Api --> Infrastructure[TaskHub.Infrastructure]
    Infrastructure --> Application
    Application --> Domain[TaskHub.Domain]
    Infrastructure --> Domain
```

As dependências apontam para dentro: o **Domain** não conhece ninguém, a **Application** conhece
apenas o Domain, e a **Infrastructure** implementa as abstrações definidas na Application.
A **Api** referencia a Infrastructure somente para compor a injeção de dependência.

| Projeto | Responsabilidade |
|---|---|
| `TaskHub.Domain` | Entidades, enums, regras de negócio, exceções de domínio |
| `TaskHub.Application` | Casos de uso, DTOs, interfaces de repositórios e serviços, validações, Result Pattern |
| `TaskHub.Infrastructure` | EF Core, DbContext, migrations, repositórios, hash de senha, provedor JWT |
| `TaskHub.Api` | Controllers, autenticação, middlewares, DI, Swagger |
| `TaskHub.Tests` | Testes unitários e de integração |

## Estrutura

```
TaskHub/
├── src/
│   ├── TaskHub.Api/
│   ├── TaskHub.Application/
│   ├── TaskHub.Domain/
│   └── TaskHub.Infrastructure/
├── tests/
│   └── TaskHub.Tests/
├── docs/
├── infrastructure/
│   └── docker/api.Dockerfile
├── docker-compose.yml
├── .env.example
├── Directory.Build.props
├── global.json
└── TaskHub.sln
```

`Directory.Build.props` centraliza as configurações comuns: nullable reference types, análise
estática (`AnalysisLevel latest-recommended`, estilo de código no build) e warnings tratados como erro.

## Pré-requisitos

- .NET SDK 10.0 (qualquer versão a partir de 10.0.100, conforme `global.json`)
- Docker com Docker Compose

## Executar com Docker

```bash
cp .env.example .env    # preencha POSTGRES_PASSWORD, JWT_SIGNING_KEY e ADMIN_PASSWORD
docker compose up -d --build
```

Sobe o PostgreSQL 17 (com volume persistente) e a API, que só inicia depois que o banco está
saudável, aplica as migrations e cria o Admin do `.env`. Se faltar algum segredo obrigatório, o
Compose recusa subir e diz qual.

| Endereço | O quê |
|---|---|
| http://localhost:8080/swagger | Swagger UI |
| http://localhost:8080/health/ready | Health check (API + banco) |

```bash
docker compose ps                 # estado e health dos serviços
docker compose logs -f api        # logs da API
docker compose down               # para os containers (mantém os dados)
docker compose down -v            # para e apaga o volume do banco
```

## Testes

```bash
dotnet test                                      # todos (os de integração precisam de Docker)
dotnet test --filter "Category!=Integration"     # só os unitários, sem Docker
dotnet test --filter "Category=Integration"      # só os de integração
```

Os testes de integração sobem a API inteira (`WebApplicationFactory`) contra um PostgreSQL 17
real, criado e descartado pelo Testcontainers. O Docker precisa estar acessível ao processo de
teste. No Windows com o Docker apenas dentro do WSL, rode a suíte de dentro do WSL.

## Comandos

```bash
dotnet restore
dotnet build
```

### Executar localmente (sem Docker para a API)

Nenhum segredo fica no repositório. Em desenvolvimento, configure-os com `dotnet user-secrets`
(um PostgreSQL acessível é necessário):

```bash
dotnet user-secrets set "ConnectionStrings:TaskHub" "Host=localhost;Port=5432;Database=taskhub;Username=taskhub;Password=<senha>" --project src/TaskHub.Api
dotnet user-secrets set "Jwt:SigningKey" "<chave com pelo menos 32 caracteres>" --project src/TaskHub.Api
dotnet user-secrets set "Seed:Admin:Email" "admin@taskhub.local" --project src/TaskHub.Api
dotnet user-secrets set "Seed:Admin:Password" "<senha forte>" --project src/TaskHub.Api
dotnet run --project src/TaskHub.Api
```

Em `Development`, as migrations são aplicadas na inicialização e o Swagger fica em `/swagger`.
Health checks: `/health/live` (processo) e `/health/ready` (inclui o banco).

## Roadmap

- [x] Etapa 0 — Preparação da solution
- [x] Etapa 1 — Domain
- [x] Etapa 2 — Application
- [x] Etapa 3 — Infrastructure
- [x] Etapa 4 — API
- [x] Etapa 5 — Testes de integração e Docker
- [ ] Etapa 6 — Documentação final
