using TaskHub.Domain.Exceptions;

namespace TaskHub.Domain.Common;

/// <summary>
/// Base das entidades persistidas: identidade, auditoria temporal e exclusão lógica.
/// </summary>
/// <remarks>
/// O instante atual é sempre recebido por parâmetro, nunca lido de um relógio estático
/// (<c>DateTime.UtcNow</c>). Assim o domínio é determinístico nos testes e a Application
/// decide a fonte de tempo, via <see cref="TimeProvider"/>.
/// </remarks>
public abstract class Entity
{
    /// <summary>Usado pelo EF Core ao materializar a entidade a partir do banco.</summary>
    protected Entity()
    {
    }

    protected Entity(DateTimeOffset now)
    {
        Guard.Utc(now, nameof(now));

        // UUID v7 é ordenado pelo tempo de criação: inserções caem no fim do índice B-tree,
        // evitando a fragmentação causada por UUID v4 aleatório no PostgreSQL.
        Id = Guid.CreateVersion7(now);
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Preenchido na exclusão lógica; registros excluídos não aceitam mais operações.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    /// <summary>Exclui logicamente a entidade.</summary>
    /// <exception cref="EntityDeletedException">A entidade já estava excluída.</exception>
    public void Delete(DateTimeOffset now)
    {
        EnsureNotDeleted();
        Touch(now);
        DeletedAt = now;
    }

    /// <summary>Registra o instante da última alteração.</summary>
    protected void Touch(DateTimeOffset now)
    {
        Guard.Utc(now, nameof(now));
        UpdatedAt = now;
    }

    /// <summary>
    /// Toda operação de escrita começa por aqui: registro excluído logicamente é imutável.
    /// </summary>
    protected void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new EntityDeletedException(GetType().Name, Id);
        }
    }
}
