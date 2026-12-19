# Endpoints

Base: `/api/v1`. JSON em camelCase, enums trafegam pelo nome (`"InProgress"`), datas em ISO 8601.
A documentação interativa fica em `/swagger` quando `Swagger:Enabled` está ligado (Development e
Docker Compose).

Todos os endpoints exigem `Authorization: Bearer <accessToken>`, exceto os marcados como públicos.

## Resumo

| Método | Rota | Descrição | Sucesso |
|---|---|---|---|
| POST | `/auth/register` | Cadastro (público) | 201 |
| POST | `/auth/login` | Login, devolve o JWT (público) | 200 |
| GET | `/auth/me` | Usuário dono do token | 200 |
| PUT | `/auth/me` | Atualiza o perfil | 200 |
| GET | `/projects` | Lista projetos | 200 |
| POST | `/projects` | Cria projeto | 201 |
| GET | `/projects/{id}` | Consulta projeto | 200 |
| PUT | `/projects/{id}` | Atualiza nome, descrição e status | 200 |
| DELETE | `/projects/{id}` | Exclusão lógica | 204 |
| GET | `/projects/{projectId}/tasks` | Lista tarefas do projeto | 200 |
| POST | `/projects/{projectId}/tasks` | Cria tarefa | 201 |
| GET | `/projects/{projectId}/tasks/{taskId}` | Consulta tarefa | 200 |
| PUT | `/projects/{projectId}/tasks/{taskId}` | Atualiza título, descrição e prazo | 200 |
| PATCH | `/projects/{projectId}/tasks/{taskId}/status` | Altera status | 200 |
| PATCH | `/projects/{projectId}/tasks/{taskId}/priority` | Altera prioridade | 200 |
| DELETE | `/projects/{projectId}/tasks/{taskId}` | Exclusão lógica | 204 |
| GET | `/health/live` | Processo no ar (público, fora de `/api/v1`) | 200 |
| GET | `/health/ready` | API e banco prontos (público, fora de `/api/v1`) | 200 |

## Autenticação

### POST /auth/register

```http
POST /api/v1/auth/register
Content-Type: application/json

{ "name": "Ana Souza", "email": "ana@mail.com", "password": "SenhaForte1" }
```

`201 Created`, com `Location: /api/v1/auth/me`:

```json
{
  "id": "01a28e2f-a513-7cc7-8d10-c9e9ecba65b9",
  "name": "Ana Souza",
  "email": "ana@mail.com",
  "role": "User",
  "isActive": true,
  "createdAt": "2026-12-19T12:00:00+00:00",
  "updatedAt": "2026-12-19T12:00:00+00:00"
}
```

Senha: 8 a 128 caracteres, com maiúscula, minúscula e dígito. Erros: `400` (dados inválidos),
`409 user.email_in_use`.

### POST /auth/login

```http
POST /api/v1/auth/login
Content-Type: application/json

{ "email": "ana@mail.com", "password": "SenhaForte1" }
```

`200 OK`:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "tokenType": "Bearer",
  "expiresAt": "2026-12-19T13:00:00+00:00",
  "user": { "id": "01a28e2f-...", "name": "Ana Souza", "email": "ana@mail.com", "role": "User", "isActive": true, "createdAt": "...", "updatedAt": "..." }
}
```

Erro: `401 auth.invalid_credentials`, igual para e-mail inexistente e senha errada.

### GET /auth/me e PUT /auth/me

```http
PUT /api/v1/auth/me
Authorization: Bearer eyJhbGciOi...
Content-Type: application/json

{ "name": "Ana Lima" }
```

O e-mail não é alterável: é a identidade de login.

## Projetos

### GET /projects

| Parâmetro | Tipo | Padrão | Observação |
|---|---|---|---|
| `page` | int | 1 | ≥ 1 |
| `pageSize` | int | 20 | 1 a 100 |
| `status` | `Active` \| `Archived` | — | |
| `search` | string | — | Trecho do nome, sem diferenciar maiúsculas |
| `sortBy` | `CreatedAt` \| `UpdatedAt` \| `Name` | `CreatedAt` | |
| `sortDirection` | `Asc` \| `Desc` | `Desc` | |

Usuário comum vê só os próprios projetos; Admin vê todos.

```http
GET /api/v1/projects?status=Active&search=backend&sortBy=Name&sortDirection=Asc&page=1&pageSize=10
```

```json
{
  "items": [
    {
      "id": "01a28e2f-a513-7cc7-8d10-c9e9ecba65b9",
      "name": "Backend .NET",
      "description": null,
      "ownerId": "01a28e2e-...",
      "status": "Active",
      "createdAt": "2026-12-19T12:00:00+00:00",
      "updatedAt": "2026-12-19T12:00:00+00:00"
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1,
  "hasNextPage": false
}
```

### POST /projects

```json
{ "name": "Portfólio", "description": "API de tarefas" }
```

`201 Created`, com `Location: /api/v1/projects/{id}`. O dono é sempre o usuário do token.

### PUT /projects/{id}

Substituição completa dos campos editáveis. `status` arquiva ou reativa o projeto; projeto
arquivado não recebe novas tarefas.

```json
{ "name": "Portfólio", "description": null, "status": "Archived" }
```

Erros: `403 project.forbidden`, `404 project.not_found`.

### DELETE /projects/{id}

`204 No Content`. Exclusão lógica: o projeto e suas tarefas deixam de ser acessíveis.

## Tarefas

Recurso aninhado no projeto: a permissão é a do projeto.

### GET /projects/{projectId}/tasks

| Parâmetro | Tipo | Padrão | Observação |
|---|---|---|---|
| `page`, `pageSize` | int | 1, 20 | Mesmas regras dos projetos |
| `status` | `Todo` \| `InProgress` \| `Done` \| `Cancelled` | — | |
| `priority` | `Low` \| `Medium` \| `High` | — | |
| `search` | string | — | Trecho do título |
| `dueBefore` | data ISO 8601 | — | Só tarefas com prazo até esse instante |
| `sortBy` | `CreatedAt` \| `DueDate` \| `Priority` \| `Title` \| `Status` | `CreatedAt` | Prioridade e status ordenam pelo significado, não alfabeticamente; sem prazo fica no fim |
| `sortDirection` | `Asc` \| `Desc` | `Desc` | |

### POST /projects/{projectId}/tasks

```json
{
  "title": "Escrever README",
  "description": "Seções de arquitetura e execução",
  "priority": "High",
  "dueDate": "2026-12-20T18:00:00Z"
}
```

`priority` é opcional (padrão `Medium`); `dueDate` é opcional e não pode estar no passado.

`201 Created`:

```json
{
  "id": "01a28e30-...",
  "projectId": "01a28e2f-...",
  "title": "Escrever README",
  "description": "Seções de arquitetura e execução",
  "priority": "High",
  "status": "Todo",
  "dueDate": "2026-12-20T18:00:00+00:00",
  "urgencyScore": 80,
  "createdAt": "2026-12-19T12:00:00+00:00",
  "updatedAt": "2026-12-19T12:00:00+00:00"
}
```

`urgencyScore` é calculado na leitura pela estratégia da prioridade (veja
[design-patterns.md](design-patterns.md#strategy)); tarefas concluídas ou canceladas valem 0.

Erros: `404` (projeto inexistente), `403` (projeto de outro usuário), `409 business_rule.violation`
(projeto arquivado), `400 domain.validation` (prazo no passado).

### PUT /projects/{projectId}/tasks/{taskId}

Substitui título, descrição e prazo. Tarefa concluída ou cancelada não aceita edição (`409`).

```json
{ "title": "README final", "description": null, "dueDate": null }
```

### PATCH .../status

```json
{ "status": "InProgress" }
```

Transições permitidas:

```mermaid
stateDiagram-v2
    [*] --> Todo
    Todo --> InProgress
    Todo --> Cancelled
    InProgress --> Todo
    InProgress --> Done
    InProgress --> Cancelled
    Done --> InProgress : reabrir
    Cancelled --> Todo : restaurar
```

Pedir o status atual não altera nada (`200`). Transição fora do diagrama:
`409 task.invalid_status_transition`.

### PATCH .../priority

```json
{ "priority": "Low" }
```

A resposta já traz o `urgencyScore` recalculado.

### DELETE /projects/{projectId}/tasks/{taskId}

`204 No Content` (exclusão lógica).

## Erros

Todos os erros seguem a RFC 9457 (`Content-Type: application/problem+json`), com dois campos
extras: `code`, um identificador estável para o cliente decidir pelo código e não pelo texto, e
`traceId`, para correlacionar com o log.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Transição de status inválida: Todo → Done.",
  "instance": "/api/v1/projects/01a28e2f-.../tasks/01a28e30-.../status",
  "code": "task.invalid_status_transition",
  "traceId": "0HN8..."
}
```

Erros de validação trazem os campos em `errors`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "Um ou mais campos são inválidos.",
  "errors": {
    "password": [
      "A senha deve conter ao menos uma letra maiúscula.",
      "A senha deve conter ao menos um dígito."
    ]
  },
  "code": "validation_failed",
  "traceId": "0HN8..."
}
```

| Status | Quando | Códigos |
|---|---|---|
| 400 | Entrada inválida ou regra de valor do domínio | `validation_failed`, `domain.validation` |
| 401 | Sem token, token inválido ou credenciais erradas | `auth.invalid_credentials` (no login) |
| 403 | Recurso de outro usuário | `project.forbidden` |
| 404 | Inexistente ou excluído | `project.not_found`, `task.not_found`, `user.not_found` |
| 409 | Regra de estado ou corrida entre requisições | `task.invalid_status_transition`, `business_rule.violation`, `entity.deleted`, `user.email_in_use` |
| 500 | Erro inesperado | Mensagem genérica; o detalhe fica só no log |

Corridas entre requisições (duas edições da mesma linha, ou dois cadastros simultâneos com o mesmo
e-mail) também respondem 409, mas pelo tratamento global de exceções e, por isso, sem `code`.
