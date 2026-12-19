using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskHub.Domain.Projects;
using TaskHub.Domain.Users;

namespace TaskHub.Infrastructure.Persistence.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    private const string Table = "projects";

    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ConfigureEntityBase(Table);

        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Project.DescriptionMaxLength);
        builder.Property(p => p.OwnerId).IsRequired();
        builder.HasEnumAsText(p => p.Status, Table, "status");

        builder.HasNotBlankCheck(Table, "name");

        // Relação declarada sem propriedade de navegação: o domínio referencia o dono só pelo Id,
        // mas o banco ainda garante a integridade. Restrict, porque usuários não são apagados de
        // verdade (exclusão lógica) e um DELETE físico acidental não deve levar projetos junto.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_projects_owner_id");

        // Atende à listagem padrão (projetos do dono, mais recentes primeiro). Parcial: registros
        // excluídos nunca são consultados, então não ocupam o índice.
        builder.HasIndex(p => new { p.OwnerId, p.CreatedAt })
            .HasFilter(EntityConfigurationExtensions.NotDeletedFilter)
            .HasDatabaseName("ix_projects_owner_id_created_at");
    }
}
