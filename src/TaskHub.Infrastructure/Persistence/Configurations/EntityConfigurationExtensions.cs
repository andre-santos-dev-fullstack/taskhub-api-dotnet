using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskHub.Domain.Common;

namespace TaskHub.Infrastructure.Persistence.Configurations;

/// <summary>Mapeamento comum a todas as entidades derivadas de <see cref="Entity"/>.</summary>
/// <remarks>
/// Os nomes de coluna em snake_case vêm da convenção <c>UseSnakeCaseNamingConvention</c>. Por isso
/// as expressões SQL escritas à mão (check constraints e filtros de índice) usam os nomes
/// físicos, como <c>deleted_at</c>, e não os nomes das propriedades.
/// </remarks>
internal static class EntityConfigurationExtensions
{
    public const string TimestampType = "timestamp with time zone";
    public const string NotDeletedFilter = "deleted_at IS NULL";

    public static void ConfigureEntityBase<T>(this EntityTypeBuilder<T> builder, string table)
        where T : Entity
    {
        builder.HasKey(e => e.Id).HasName($"pk_{table}");

        // O Id (UUID v7) é gerado pelo domínio; o banco nunca gera a chave.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.CreatedAt).HasColumnType(TimestampType).IsRequired();
        builder.Property(e => e.UpdatedAt).HasColumnType(TimestampType).IsRequired();
        builder.Property(e => e.DeletedAt).HasColumnType(TimestampType);

        // Exclusão lógica aplicada a toda consulta: um registro excluído simplesmente não existe
        // para a aplicação. IgnoreQueryFilters() fica disponível para auditoria, se um dia precisar.
        builder.HasQueryFilter(e => e.DeletedAt == null);

        // Concorrência otimista com a coluna de sistema xmin do PostgreSQL: ela muda a cada UPDATE,
        // então duas requisições que editam a mesma linha não sobrescrevem uma à outra em silêncio.
        // Não cria coluna nova; o Npgsql lê a que o PostgreSQL já mantém.
        builder.Property<uint>("Version").IsRowVersion();

        builder.ToTable(table, t =>
        {
            t.HasCheckConstraint($"ck_{table}_updated_at", "updated_at >= created_at");
            t.HasCheckConstraint($"ck_{table}_deleted_at", "deleted_at IS NULL OR deleted_at >= created_at");
        });
    }

    /// <summary>
    /// Grava o enum como texto, com uma check constraint listando os valores válidos.
    /// </summary>
    /// <remarks>
    /// Texto em vez de inteiro: o dado é legível numa consulta direta ao banco e não se corrompe se
    /// alguém reordenar os membros do enum. A constraint impede que outro cliente do banco grave um
    /// valor que a aplicação não saberia ler.
    /// </remarks>
    public static void HasEnumAsText<TEntity, TEnum>(
        this EntityTypeBuilder<TEntity> builder,
        System.Linq.Expressions.Expression<Func<TEntity, TEnum>> property,
        string table,
        string column)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var names = Enum.GetNames<TEnum>();

        builder.Property(property)
            .HasConversion<string>()
            .HasMaxLength(names.Max(n => n.Length))
            .IsRequired();

        var allowed = string.Join(", ", names.Select(n => $"'{n}'"));
        builder.ToTable(t => t.HasCheckConstraint($"ck_{table}_{column}", $"{column} IN ({allowed})"));
    }

    /// <summary>Impede texto composto só de espaços, que passaria pelo NOT NULL.</summary>
    public static void HasNotBlankCheck<TEntity>(this EntityTypeBuilder<TEntity> builder, string table, string column)
        where TEntity : class =>
        builder.ToTable(t => t.HasCheckConstraint($"ck_{table}_{column}_not_blank", $"char_length(btrim({column})) > 0"));
}
