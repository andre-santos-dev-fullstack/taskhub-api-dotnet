# Autenticação e autorização

Autenticação por **JWT Bearer** (access token, sem refresh token nesta versão), senhas com o hasher
do **ASP.NET Core Identity** e autorização em dois níveis: papel (`User` ou `Admin`) e
propriedade do recurso.

## Fluxo

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant API as TaskHub API
    participant DB as PostgreSQL

    C->>API: POST /api/v1/auth/register {name, email, password}
    API->>API: valida formato e força da senha
    API->>API: hash PBKDF2 (Identity)
    API->>DB: INSERT users (role = User)
    API-->>C: 201 Created

    C->>API: POST /api/v1/auth/login {email, password}
    API->>DB: busca por e-mail normalizado
    API->>API: verifica hash
    API-->>C: 200 {accessToken, tokenType: Bearer, expiresAt, user}

    C->>API: GET /api/v1/projects (Authorization: Bearer ...)
    API->>API: valida assinatura, emissor, audiência, expiração
    API->>API: política: autenticado? dono ou Admin?
    API-->>C: 200 / 401 / 403
```

## Senhas

```csharp
// src/TaskHub.Infrastructure/Security/IdentityPasswordHasher.cs
public string Hash(string password) => _hasher.HashPassword(AnyUser, password);
```

- Formato V3 do Identity: **PBKDF2-HMAC-SHA512, salt aleatório de 128 bits, 100 mil iterações**.
  O próprio hash guarda versão e parâmetros, então mudanças futuras de algoritmo continuam lendo
  hashes antigos.
- O domínio nunca vê a senha: `User.Create` recebe o hash já calculado.
- Regras no cadastro (`RegisterUserRequestValidator`): 8 a 128 caracteres, com maiúscula, minúscula
  e dígito. O teto de 128 evita que senhas enormes virem um vetor de negação de serviço pelo custo
  do PBKDF2.
- O login **não** repete as regras de força: se elas mudarem, usuários com senhas antigas ainda
  precisam conseguir entrar.

## Emissão do token

```csharp
// src/TaskHub.Infrastructure/Security/JwtAccessTokenProvider.cs
var descriptor = new SecurityTokenDescriptor
{
    Issuer = jwt.Issuer,
    Audience = jwt.Audience,
    IssuedAt = now.UtcDateTime,
    NotBefore = now.UtcDateTime,
    Expires = expiresAt.UtcDateTime,
    Subject = new ClaimsIdentity(
    [
        new Claim(TaskHubClaims.UserId, user.Id.ToString()),
        new Claim(TaskHubClaims.Email, user.Email),
        new Claim(TaskHubClaims.Name, user.Name),
        new Claim(TaskHubClaims.Role, user.Role.ToString()),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
    ]),
    SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
};
```

Exemplo de payload (valores ilustrativos):

```json
{
  "sub": "01a28e2f-a513-7cc7-8d10-c9e9ecba65b9",
  "email": "ana@mail.com",
  "name": "Ana",
  "role": "User",
  "jti": "5b0c6c1e-...",
  "iss": "taskhub-api",
  "aud": "taskhub-clients",
  "iat": 1797000000,
  "nbf": 1797000000,
  "exp": 1797003600
}
```

O payload de um JWT é apenas codificado em Base64, não cifrado: por isso o token leva só o
necessário para autorizar, nada sensível.

## Validação do token

A Api valida com as **mesmas** `JwtOptions` que emitem o token, então emissor e validador nunca
divergem:

```csharp
// src/TaskHub.Api/Configuration/ApiServiceCollectionExtensions.cs
bearer.MapInboundClaims = false;

bearer.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = jwt.Issuer,
    ValidateAudience = true,
    ValidAudience = jwt.Audience,
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = jwt.CreateSigningKey(),
    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
    ValidateLifetime = true,
    ClockSkew = TimeSpan.FromSeconds(30),
    NameClaimType = TaskHubClaims.Name,
    RoleClaimType = TaskHubClaims.Role,
};
```

| Parâmetro | Por quê |
|---|---|
| `ValidAlgorithms = [HS256]` | Aceitar só o algoritmo emitido impede ataques de troca de algoritmo pelo header do token |
| `ClockSkew = 30s` | O padrão é 5 minutos; um token expirado não deve valer por mais 5 minutos |
| `MapInboundClaims = false` | Mantém `sub` e `role` com os nomes curtos, sem a conversão para URIs longas do WS-Federation |
| `RoleClaimType = "role"` | Faz `User.IsInRole("Admin")` ler a claim emitida |

Os testes de integração cobrem token ausente, adulterado, expirado e de outro emissor, todos
respondendo 401 (`tests/TaskHub.Tests/Integration/AuthEndpointsTests.cs`).

## Autorização

**Seguro por padrão.** Uma política de fallback exige usuário autenticado em todo endpoint. Só o
que é explicitamente público declara `[AllowAnonymous]`: cadastro, login e health checks.

```csharp
// src/TaskHub.Api/Configuration/ApiServiceCollectionExtensions.cs
services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
```

Esquecer um `[Authorize]` num controller novo não deixa nada aberto.

**Papéis.** `User` (padrão de todo cadastro) e `Admin`. O papel vem da claim `role` e é lido pela
Application através de `ICurrentUser.IsAdmin`:

```csharp
// src/TaskHub.Api/Security/HttpCurrentUser.cs
public bool IsAdmin => Principal.IsInRole(nameof(UserRole.Admin));
```

**Propriedade do recurso.** A regra de negócio "o dono acessa; o Admin acessa qualquer projeto"
fica na Application (`ProjectAccessService`), porque depende do dado e não só do token. Tarefas
herdam a permissão do projeto.

| Situação | Resposta |
|---|---|
| Sem token, token inválido ou expirado | 401 |
| Projeto de outro usuário (não Admin) | 403 `project.forbidden` |
| Projeto inexistente ou excluído | 404 `project.not_found` |
| Listagem de projetos | Usuário vê os seus; Admin vê todos |

**Como existe um Admin.** O cadastro público sempre atribui `User`; o papel nunca vem da requisição,
o que seria escalada de privilégio. O primeiro Admin é criado pelo `AdminUserSeeder` na
inicialização, a partir de `Seed:Admin:Email` e `Seed:Admin:Password`. O seed é idempotente e
aplica à senha as mesmas regras do cadastro público.

## Configuração e segredos

Nenhum segredo fica no repositório.

| Chave | Origem | Observação |
|---|---|---|
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpirationMinutes` | `appsettings.json` | Não são segredos |
| `Jwt:SigningKey` | variável `Jwt__SigningKey`, user-secrets ou `.env` (`JWT_SIGNING_KEY`) | Mínimo de 32 bytes |
| `Seed:Admin:Email`, `Seed:Admin:Password` | variáveis, user-secrets ou `.env` | Opcional; sem e-mail, não cria Admin |

As opções são validadas na inicialização (`JwtOptionsValidator`, com `ValidateOnStart`): sem
issuer, sem audience, com chave menor que 32 bytes ou validade fora de 1 a 1440 minutos, a API
não sobe.

## Outras decisões de segurança

- **Mesma resposta para e-mail inexistente, senha errada e usuário inativo** (401
  `auth.invalid_credentials`), para não revelar quais e-mails estão cadastrados.
- **O dono de um projeto vem do token**, nunca do corpo da requisição.
- **`/auth/me` lê o usuário do banco** em vez de confiar nas claims: um token ainda válido pode
  pertencer a um usuário alterado ou excluído depois da emissão.
- **E-mail normalizado** (sem espaços, minúsculas) na gravação e na busca.

## Limitações desta versão

| Limitação | Evolução natural |
|---|---|
| Sem refresh token: ao expirar, o usuário faz login de novo | Refresh token rotativo, guardado com hash e associado ao dispositivo |
| Sem revogação de token antes do vencimento | Lista de `jti` revogados ou validade curta + refresh token |
| Sem limite de tentativas de login | Rate limiting do ASP.NET Core no endpoint de login |
| O login responde mais rápido para e-mail inexistente (não calcula hash) | Verificar contra um hash fictício também nesse caso |
| Chave simétrica (HS256) compartilhada | Chaves assimétricas (RS256/ES256) se outros serviços precisarem validar tokens |
