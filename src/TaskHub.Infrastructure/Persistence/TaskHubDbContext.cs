using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Domain.Projects;
using TaskHub.Domain.Tasks;
using TaskHub.Domain.Users;

namespace TaskHub.Infrastructure.Persistence;

/// <summary>
/// Contexto do EF Core e, ao mesmo tempo, a Unit of Work da aplicação.
/// </summary>
/// <remarks>
/// O DbContext já rastreia as alterações de todos os repositórios do escopo da requisição e as grava
/// numa transação só em <see cref="DbContext.SaveChangesAsync(CancellationToken)"/>. Implementar
/// <see cref="IUnitOfWork"/> aqui reaproveita isso diretamente, sem uma classe intermediária que
/// apenas repassaria a chamada.
/// </remarks>
public sealed class TaskHubDbContext(DbContextOptions<TaskHubDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    /// <summary>
    /// Commit da Unit of Work, traduzindo os conflitos do banco para
    /// <see cref="PersistenceConflictException"/>.
    /// </summary>
    /// <remarks>
    /// Implementação explícita: quem usa a abstração recebe a tradução, enquanto o
    /// <c>SaveChangesAsync</c> público do DbContext continua com o comportamento padrão do EF Core.
    /// </remarks>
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
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        })
        {
            // A mensagem chega ao cliente: sem nome de constraint, que exporia o esquema do banco.
            // O detalhe completo continua na exceção interna, que vai para o log.
            throw new PersistenceConflictException("Já existe um registro com estes dados.", exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Uma classe IEntityTypeConfiguration por entidade: o mapeamento de cada tabela fica isolado
        // e o DbContext não cresce a cada entidade nova.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaskHubDbContext).Assembly);
    }
}
