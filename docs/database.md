# Banco de dados

PostgreSQL 17 (compatível com 16+), acessado pelo EF Core 10 com Npgsql. Todo o esquema vem da
migration `InitialCreate` (`src/TaskHub.Infrastructure/Persistence/Migrations`), gerada a partir
das configurações Fluent API.

## Modelo

```mermaid
erDiagram
    users ||--o{ projects : "owner_id"
    projects ||--o{ tasks : "project_id"

    users {
        uuid id PK
        varchar_150 name
        varchar_254 email "único entre não excluídos"
        varchar_512 password_hash
        varchar_5 role "User | Admin"
        boolean is_active
        timestamptz created_at
        timestamptz updated_at
        timestamptz deleted_at "nulo = ativo"
    }
    projects {
        uuid id PK
        varchar_150 name
        varchar_2000 description "opcional"
        uuid owner_id FK
        varchar_8 status "Active | Archived"
        timestamptz created_at
        timestamptz updated_at
        timestamptz deleted_at
    }
    tasks {
        uuid id PK
        uuid project_id FK
        varchar_200 title
        varchar_4000 description "opcional"
        varchar_6 priority "Low | Medium | High"
        varchar_10 status "Todo | InProgress | Done | Cancelled"
        timestamptz due_date "opcional"
        timestamptz created_at
        timestamptz updated_at
        timestamptz deleted_at
    }
```

## Convenções

| Convenção | Como |
|---|---|
| Nomes em snake_case | `UseSnakeCaseNamingConvention()` (EFCore.NamingConventions) para colunas; tabelas, chaves, FKs, índices e constraints com nome explícito |
| Chave primária UUID | UUID v7 gerado pelo domínio (`Guid.CreateVersion7`), `ValueGeneratedNever()` |
| Datas | `timestamp with time zone`, sempre gravadas em UTC (o domínio recusa instantes com outro offset) |
| Auditoria | `created_at`, `updated_at` e `deleted_at` em todas as tabelas |
| Enums | Gravados como texto, com check constraint dos valores válidos |
| Relacionamentos | Declarados explicitamente com `HasOne<T>().WithMany().HasForeignKey(...)`, sem depender de convenção |

O mapeamento comum fica num único método, aplicado por todas as entidades:

```csharp
// src/TaskHub.Infrastructure/Persistence/Configurations/EntityConfigurationExtensions.cs
public static void ConfigureEntityBase<T>(this EntityTypeBuilder<T> builder, string table)
    where T : Entity
{
    builder.HasKey(e => e.Id).HasName($"pk_{table}");
    builder.Property(e => e.Id).ValueGeneratedNever();

    builder.Property(e => e.CreatedAt).HasColumnType(TimestampType).IsRequired();
    builder.Property(e => e.UpdatedAt).HasColumnType(TimestampType).IsRequired();
    builder.Property(e => e.DeletedAt).HasColumnType(TimestampType);

    builder.HasQueryFilter(e => e.DeletedAt == null);
    builder.Property<uint>("Version").IsRowVersion();

    builder.ToTable(table, t =>
    {
        t.HasCheckConstraint($"ck_{table}_updated_at", "updated_at >= created_at");
        t.HasCheckConstraint($"ck_{table}_deleted_at", "deleted_at IS NULL OR deleted_at >= created_at");
    });
}
```

**Por que UUID v7:** um UUID v4 é aleatório, e cada inserção cai num ponto qualquer do índice
B-tree da chave primária, fragmentando-o. O v7 começa pelo timestamp, então as inserções vão para o
fim do índice, como um inteiro sequencial, sem expor uma sequência adivinhável.

**Por que enums como texto:** o dado fica legível numa consulta direta e não se corrompe se alguém
reordenar os membros do enum. O custo é a ordenação (veja abaixo).

## Constraints

| Constraint | Regra |
|---|---|
| `ck_*_updated_at` | `updated_at >= created_at` |
| `ck_*_deleted_at` | `deleted_at IS NULL OR deleted_at >= created_at` |
| `ck_users_role`, `ck_projects_status`, `ck_tasks_priority`, `ck_tasks_status` | Só os valores do enum |
| `ck_users_name_not_blank`, `ck_projects_name_not_blank`, `ck_tasks_title_not_blank` | `char_length(btrim(coluna)) > 0`: impede texto só de espaços, que passaria pelo `NOT NULL` |
| `fk_projects_owner_id`, `fk_tasks_project_id` | `ON DELETE RESTRICT`: nada é apagado em cascata |

As constraints repetem, de propósito, regras que a aplicação já valida. Elas protegem o dado contra
qualquer outro cliente do banco e contra corridas entre requisições.

## Índices

| Índice | Colunas | Filtro | Atende |
|---|---|---|---|
| `ux_users_email` (único) | `email` | `deleted_at IS NULL` | Login e checagem de e-mail; permite reusar o e-mail de uma conta excluída |
| `ix_projects_owner_id_created_at` | `owner_id, created_at` | `deleted_at IS NULL` | Listagem padrão: projetos do dono, mais recentes primeiro |
| `ix_tasks_project_id_created_at` | `project_id, created_at` | `deleted_at IS NULL` | Listagem padrão de tarefas |
| `ix_tasks_project_id_status` | `project_id, status` | `deleted_at IS NULL` | Filtro por status |
| `ix_tasks_project_id_due_date` | `project_id, due_date` | `deleted_at IS NULL AND due_date IS NOT NULL` | Filtro "vence até" e ordenação por prazo |

Todos os índices são **parciais**: registros excluídos nunca são consultados, então não ocupam
espaço no índice.

O índice único de e-mail é também a **garantia final** contra dois cadastros simultâneos: a
checagem prévia do caso de uso não impede uma corrida, o índice sim. O teste
`DuplicateEmail_PassingTheEarlyCheck_IsStoppedByTheUniqueIndex` reproduz essa corrida.

A busca textual usa `ILIKE '%termo%'`, que não aproveita índice B-tree. Para o volume deste projeto
isso é adequado; com volume maior, o caminho seria um índice GIN com a extensão `pg_trgm`.

## Exclusão lógica

`DELETE` na API grava `deleted_at`; nenhuma linha é apagada. Um filtro global do EF Core esconde os
registros excluídos de **todas** as consultas:

```csharp
builder.HasQueryFilter(e => e.DeletedAt == null);
```

Além do filtro, as próprias entidades recusam qualquer operação depois de excluídas
(`EntityDeletedException`). Para auditoria, `IgnoreQueryFilters()` ainda alcança os registros.

## Concorrência otimista

Cada tabela usa a coluna de sistema `xmin` do PostgreSQL como token de concorrência. Ela muda a cada
`UPDATE`, então duas requisições que leram a mesma versão de uma linha não sobrescrevem uma à outra
em silêncio: a segunda recebe 409.

```csharp
builder.Property<uint>("Version").IsRowVersion();
```

O Npgsql mapeia essa propriedade para `xmin`, e a migration **não** cria coluna nova:

```csharp
// TaskHubDbContextModelSnapshot.cs (gerado)
b.Property<uint>("Version")
    .IsConcurrencyToken()
    .ValueGeneratedOnAddOrUpdate()
    .HasColumnType("xid")
    .HasColumnName("xmin");
```

O teste `ConcurrentUpdates_SecondWriterGetsConflict` comprova o comportamento contra um PostgreSQL
real.

## Ordenação de enums gravados como texto

Ordenar a coluna `priority` daria ordem alfabética: `High`, `Low`, `Medium`. O repositório ordena
pela posição do valor no enum, num `CASE` gerado a partir dos próprios valores (SQL equivalente à
expressão montada em `TaskRepository.RankBy`):

```sql
ORDER BY CASE
    WHEN priority = 'High' THEN 2
    WHEN priority = 'Medium' THEN 1
    WHEN priority = 'Low' THEN 0
    ELSE 0
END DESC, id DESC
```

Como o `CASE` é gerado do enum, uma prioridade nova já sai ordenada certo. O `id` no final deixa a
ordem total: registros empatados não trocam de página entre requisições.

## Migrations

Geradas a partir da própria Infrastructure, com uma `IDesignTimeDbContextFactory`, sem depender da
Api:

```bash
dotnet ef migrations add NomeDaMigration --project src/TaskHub.Infrastructure --startup-project src/TaskHub.Infrastructure --output-dir Persistence/Migrations
```

Aplicar num banco (defina `ConnectionStrings__TaskHub` no ambiente antes):

```bash
dotnet ef database update --project src/TaskHub.Infrastructure --startup-project src/TaskHub.Infrastructure
```

Gerar o script SQL para revisão ou para aplicar em produção:

```bash
dotnet ef migrations script --idempotent --project src/TaskHub.Infrastructure --startup-project src/TaskHub.Infrastructure
```

Em Development e no Docker Compose, a API aplica as migrations sozinha na inicialização
(`Database:ApplyMigrationsOnStartup`). Em produção esse flag fica desligado: com várias réplicas, o
recomendado é aplicar o script antes do deploy.

A tabela de histórico do EF Core segue a mesma convenção: `__ef_migrations_history`.
